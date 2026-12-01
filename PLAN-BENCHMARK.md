# Plan: benchmark de EF Core vs. Dapper con .NET 10 y SQL Server

Crear una solución `DapperVsEf.slnx` con proyectos `net10.0`, BenchmarkDotNet y una instancia reproducible de SQL Server en Docker. El objetivo es medir tiempo y asignaciones de memoria de operaciones equivalentes, y contrastar las hipótesis del [README](README.md) con evidencia del entorno utilizado.

Este documento define trabajo por implementar. No contiene resultados de benchmarks ni implica que la solución o el contenedor ya existan.

## 1. Alcance y decisiones

| Elemento | Decisión propuesta |
|---|---|
| Plataforma | .NET 10, C# 14 y EF Core 10; fijar versiones exactas al implementar |
| Solución | `DapperVsEf.slnx` |
| Base de datos | SQL Server 2022 Developer en Docker, compatibilidad 160 |
| Ejecución | Aplicación de consola en el host; SQL Server en un contenedor local |
| Medición | BenchmarkDotNet, compilación Release, métodos asíncronos |
| Acceso a datos | EF Core con proveedor SQL Server y Dapper; ambos con la misma versión de `Microsoft.Data.SqlClient` |
| Esquema | Scripts SQL versionados como única fuente del esquema; EF mapea ese esquema |
| Validación | Pruebas de integración xUnit contra SQL Server real |
| Primera entrega | Lecturas por ID, paginación y reporte de tiempo/memoria |
| Entrega completa | Relaciones, escrituras individuales, lotes y operaciones por conjuntos |

EF Core 10 requiere .NET 10. El SDK 10 genera soluciones `.slnx` por defecto; se utilizará igualmente `--format slnx` para expresar la intención. Fuentes: [requisitos de EF Core 10](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew) y [formato de soluciones del SDK](https://learn.microsoft.com/en-us/dotnet/core/compatibility/sdk/10.0/dotnet-new-sln-slnx-default).

Se propone una arquitectura pequeña, orientada al experimento. La comparación requiere EF Core, LINQ y SQL parametrizado, por lo que las convenciones de una API empresarial basada exclusivamente en Dapper y procedimientos almacenados no aplican a este laboratorio. No se necesita una API HTTP ni seis capas para medir el acceso a datos.

Native AOT, Dapper.AOT, arranque en frío, streaming y concurrencia quedan como ampliaciones independientes. No se mezclarán con los resultados de ejecución JIT y cachés calientes de la primera entrega.

## 2. Hipótesis derivadas del README

Los porcentajes y ganadores indicados en el README son hipótesis, no criterios de aceptación. Un resultado distinto también es válido si el experimento es correcto.

| Hipótesis | Experimento |
|---|---|
| Dapper tiene menor sobrecarga en consultas pequeñas | Consulta por ID con contrato y columnas idénticos |
| Dapper se aproxima al costo de ADO.NET directo | Piso `SqlCommand` + `SqlDataReader` escrito a mano en consulta por ID y página |
| EF reduce la diferencia en lecturas optimizadas | Proyección a DTO, consulta compilada y pooling medidos por separado |
| El tracking añade costo, creciente con el volumen | Misma consulta de entidades con tracking y `AsNoTracking()`, por ID y en 1.000 y 10.000 filas |
| Los grafos dependen de la estrategia de carga | JOIN con deduplicación, `Include` y consultas divididas |
| Las escrituras con tracking tienen mayor costo | Inserción individual y lote transaccional con `SaveChangesAsync` |
| Las operaciones por conjuntos pueden acercarse | SQL `UPDATE`/`DELETE` contra `ExecuteUpdateAsync`/`ExecuteDeleteAsync` |
| El SQL explícito puede reducir diferencias | Mismo SQL parametrizado mediante Dapper y `Database.SqlQuery<T>()` |
| El batching puede dominar el costo de insertar un lote | Dapper secuencial, Dapper con TVP y batching de EF, registrando viajes a SQL Server |
| La traducción de colecciones afecta planes y reutilización | Listas de IDs con cardinalidad fija y variable; SQL y planes observados |

## 3. Estructura y dependencias

```text
DapperVsEf.slnx
global.json
Directory.Build.props
Directory.Packages.props
compose.yaml
.env.example
src/
  DapperVsEf.Contracts/          # Entidades, DTOs y parámetros compartidos
  DapperVsEf.Data/               # DbContext, consultas EF y consultas Dapper
tools/
  DapperVsEf.Database/           # Consola: esquema, seed y verificación
benchmarks/
  DapperVsEf.Benchmarks/         # Runner, configuración y clases por escenario
tests/
  DapperVsEf.IntegrationTests/   # Equivalencia funcional y estado de escrituras
sql/
  001-schema.sql
  002-indexes.sql
  003-table-types.sql            # Tipo dbo.ProductInsertType para inserts con TVP
scripts/
  benchmark.sh                  # Preparación y ejecución secuencial
docs/
  results/                      # Informes seleccionados y manifiesto del entorno
```

`Data` depende de `Contracts`. El runner y las pruebas dependen de ambos. La herramienta de base de datos utiliza `SqlClient` y los scripts SQL; no depende de un ORM para crear o poblar el esquema. No habrá un repositorio genérico que oculte qué consulta se está midiendo.

Paquetes previstos: `BenchmarkDotNet`, `Dapper`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.Data.SqlClient`, xUnit y su integración con `dotnet test`. Seleccionar versiones estables compatibles con .NET 10, centralizarlas en `Directory.Packages.props` y versionar los archivos de bloqueo NuGet. Fijar el SDK en `global.json`; no usar versiones flotantes en una corrida publicada.

## 4. SQL Server en Docker

Crear `compose.yaml` con estas características:

- Imagen oficial `mcr.microsoft.com/mssql/server`, variante SQL Server 2022. Al implementar, seleccionar un CU y fijar su digest; registrar también `SELECT @@VERSION`.
- `ACCEPT_EULA=Y`, `MSSQL_PID=Developer` y contraseña desde `MSSQL_SA_PASSWORD` en un `.env` local ignorado por Git. `.env.example` documentará las variables sin credenciales reales.
- Puerto del host configurable, enlazado a `127.0.0.1`; volumen persistente para `/var/opt/mssql`.
- Healthcheck con una consulta `SELECT 1`, comprobando la ubicación de `sqlcmd` en la imagen seleccionada. `docker compose up -d --wait` debe esperar disponibilidad real.
- Presupuesto inicial propuesto: 2 CPU y 4 GiB para el contenedor, con memoria máxima de SQL Server por debajo del límite. Registrar límites efectivos y recursos del host; ajustarlos antes de fijar el entorno de comparación.
- Runner y contenedor comparten el host y compiten por CPU. Fijar los núcleos del contenedor con `cpuset` y ejecutar el runner con afinidad a núcleos distintos; registrar ambas asignaciones en el manifiesto.
- Bases separadas `DapperVsEfBench` y `DapperVsEfTests`. La herramienta de preparación aplicará scripts y seed explícitamente; no asumirá ejecución automática de scripts al iniciar la imagen.

El runner leerá `BENCHMARK_CONNECTION_STRING` del entorno; las pruebas usarán `TEST_CONNECTION_STRING`. La carga de `.env` por Compose no exporta esas variables al proceso .NET: el script de ejecución deberá resolverlo y transmitirlas a los procesos hijos de BenchmarkDotNet sin imprimir secretos. Para el certificado local del contenedor se documentará `Encrypt=True;TrustServerCertificate=True` como configuración de laboratorio.

SQL Server en contenedores requiere un entorno compatible x86-64. Si el equipo es ARM, usar un host x86-64 y reportar la latencia de red; evitar publicar emulación como referencia comparable. Véase la [guía oficial de contenedores de SQL Server](https://learn.microsoft.com/en-us/sql/linux/install-upgrade/quickstart-install-docker?view=sql-server-ver16).

## 5. Modelo y datos reproducibles

Usar un dominio de ventas que permita consultas simples y relaciones:

| Tabla | Campos principales | Índices propuestos |
|---|---|---|
| `Customers` | `Id`, `Name`, `Email` | PK `Id` |
| `Products` | `Id`, `Name`, `CategoryId`, `Price`, `Stock` | PK; índices `(CategoryId, Id)` y `(Name, Id)` con columnas de proyección incluidas |
| `Orders` | `Id`, `CustomerId`, `CreatedAt`, `Status` | PK; índice `(CustomerId, CreatedAt, Id)` |
| `OrderItems` | `Id`, `OrderId`, `ProductId`, `Quantity`, `UnitPrice` | PK; índice `OrderId` |

Configurar las FK, longitudes de texto y tipos explícitamente: por ejemplo, `decimal(18,2)` y `datetime2`. Los parámetros SQL deben coincidir en tipo, longitud y precisión para evitar conversiones implícitas que alteren el plan.

Para todo filtro de texto en Dapper, usar `DbString` con `Value`, `Length`, `IsAnsi` e `IsFixedLength` explícitos. Por ejemplo, `Products.Name` será `nvarchar(100)` y EF lo mapeará con `HasMaxLength(100).IsUnicode(true)`:

```csharp
new { Name = new DbString { Value = name, Length = 100, IsAnsi = false, IsFixedLength = false } }
```

Para `varchar`, usar `IsAnsi = true`; para `char`/`nchar`, ajustar también `IsFixedLength`. No confiar en la inferencia de strings de objetos anónimos: puede producir tamaño 4.000 en lugar del declarado. La pasada diagnóstica capturará `SqlDbType`, `Size`, `Precision` y `Scale` de los comandos efectivos de ambos ORM, incluidos valores nulos y límites de longitud. La equivalencia se verificará contra los parámetros realmente enviados por EF. Véase la [implementación de DbString](https://raw.githubusercontent.com/DapperLib/Dapper/main/Dapper/DbString.cs).

El seed tendrá semilla fija `42`, fecha de referencia constante y distribución documentada de categorías, estados y clientes. Se puede utilizar `SqlBulkCopy` para prepararlo; su tiempo queda fuera de las mediciones.

| Perfil | Clientes | Productos | Pedidos | Detalles |
|---|---:|---:|---:|---:|
| Smoke | 100 | 1.000 | 1.000 | 5.000 |
| Standard | 10.000 | 100.000 | 100.000 | 500.000 |
| Large, opcional | 100.000 | 1.000.000 | 1.000.000 | 5.000.000 |

Preparar un perfil por ejecución completa. Registrar conteos y checksum de contenido; actualizar estadísticas después de sembrar. El reset deberá limitarse a las bases del laboratorio y exigir una opción explícita, evitando cambios accidentales sobre otra conexión.

## 6. Matriz de benchmarks

Cada fila representa una familia con su propia línea base Dapper. Comparar únicamente métodos con el mismo contrato de salida, parámetros y volumen de trabajo. Cuando haya varias estrategias Dapper, identificar explícitamente cuál se usa como baseline y publicar todas las variantes con su nombre.

| Familia | Parámetros | Dapper | EF Core |
|---|---|---|---|
| Producto por ID, entidad | ID existente y ausente | `QuerySingleOrDefaultAsync<Product>` | Tracking y `AsNoTracking`, mismo modelo |
| Producto por ID, DTO | ID existente y ausente | SQL con columnas explícitas | Proyección LINQ; luego compilada y pooling |
| Productos por nombre | Igualdad; texto existente y ausente | SQL con `DbString` y orden por ID | `Where` y proyección, mapeo `nvarchar(100)` |
| Productos por lista de IDs | 10 y 100 IDs; distribución dispersa determinista | `WHERE Id IN @Ids`, expansión de parámetros | `ids.Contains(p.Id)`, traducción predeterminada de EF Core 10 |
| Página de productos | Tamaños 20 y 100; offset 0 y 1.000 | SQL con `ORDER BY Id` | `Where`, `OrderBy`, `Skip`, `Take`, proyección |
| Lectura de volumen, DTO | 100, 1.000 y 10.000 filas | Resultado completamente materializado | Proyección a la misma colección DTO |
| Lectura de volumen, entidad | 1.000 y 10.000 filas | `QueryAsync<Product>` completamente materializado | Entidades con tracking y con `AsNoTracking`, mismo modelo |
| SQL idéntico | ID y página | SQL parametrizado | `Database.SqlQuery<T>()` con SQL y parámetros equivalentes |
| Pedido con detalles | 1 y 100 pedidos, orden estable | Multi-mapping y deduplicación | `Include` con consulta única y `AsSplitQuery` |
| Insert individual | 1 producto; devuelve ID generado | `INSERT ... OUTPUT INSERTED.Id` | `Add` y `SaveChangesAsync`, devuelve ID |
| Insert por lote | 100 y 1.000 productos; devuelve cantidad | Variantes `DapperLoop` y `DapperTvp`; transacción única por lote | `AddRange` y `SaveChangesAsync`, batching del proveedor |
| Update individual | Leer producto, cambiar precio, persistir | SELECT + UPDATE | Consulta con tracking + `SaveChangesAsync` |
| Update por conjunto | 100 y 1.000 filas calificadas | Un `UPDATE` | `ExecuteUpdateAsync` |
| Delete por conjunto | 100 y 1.000 filas calificadas | Un `DELETE` | `ExecuteDeleteAsync` |

Para grafos, ambos métodos devolverán un DTO de pedido con sus detalles, sin duplicados y con orden estable. Incluir el costo de ensamblar ese resultado; registrar consultas y viajes a la base porque `AsSplitQuery` cambia la estrategia.

### Piso ADO.NET

Las familias "Producto por ID, DTO" y "Página de productos" incluirán una variante `AdoNet`: `SqlCommand` con parámetros tipados y `SqlDataReader` leído por ordinal, escrita a mano, con el mismo SQL, contrato de salida y frontera de medición que la variante Dapper. Su función es estimar el costo del viaje a SQL Server y de la lectura mínima, para separar ese costo de la sobrecarga de cada ORM.

Dapper sigue siendo el baseline de cada familia. La variante `AdoNet` se publica como referencia: el informe calculará la sobrecarga absoluta de cada variante como `tiempo variante − tiempo AdoNet`, con su dispersión. Si esa diferencia es menor que el ruido, se reportará como "no concluyente". No extender el piso a las demás familias salvo que una diferencia observada lo justifique.

### Inserciones por lote: separar estrategias de envío

Incluir estas tres variantes obligatorias bajo el mismo contrato de cantidad insertada y atomicidad:

| Variante | Estrategia | Qué registrar |
|---|---|---|
| `DapperLoop` (baseline de la familia) | `ExecuteAsync(sql, items, tx)`, ejecución secuencial por fila | N ejecuciones DML para N filas, además del control transaccional |
| `DapperTvp` | Un parámetro `dbo.ProductInsertType` y un `INSERT ... SELECT FROM @Rows` | Un comando DML para el lote completo, además del control transaccional |
| `EfSaveChanges` | `AddRange` y `SaveChangesAsync` | Batches, comandos, parámetros y viajes efectivos |

El tipo TVP tendrá las columnas insertables y sus mismos tipos SQL. Enviarlo mediante `AsTableValuedParameter("dbo.ProductInsertType")`; devolver el conteo mediante `SELECT @@ROWCOUNT` inmediatamente después del INSERT. Incluir en la medición la construcción del payload TVP, de los parámetros Dapper y de las entidades EF desde una entrada común preparada fuera del cronómetro. La generación aleatoria de datos seguirá excluida.

TVP reduce viajes, pero cambia también el trabajo del servidor y no dispone de estadísticas de columnas. Compararlo con EF mide estrategias completas; no atribuir toda diferencia al ChangeTracker. Registrar asimismo la devolución de claves generadas que EF necesite internamente. Fuente: [parámetros con valores de tabla en SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/tables/use-table-valued-parameters-database-engine).

EF agrupa operaciones según el proveedor, su configuración y límites. SQL Server tiene un máximo de batch predeterminado documentado de 42 sentencias en EF; no inferir de ello un número fijo de viajes para los INSERT. Capturar el SQL efectivo y registrar `MinBatchSize`/`MaxBatchSize`. Fuente: [batching de EF Core](https://learn.microsoft.com/en-us/ef/core/performance/efficient-updating).

No llamar “bulk insert” a `DapperLoop`: una colección de parámetros implica ejecuciones repetidas. La comparación de esta variante contra EF se etiquetará como secuencial frente a batching. Las API de Dapper están documentadas en su [repositorio oficial](https://github.com/DapperLib/Dapper).

Una variante adicional con `VALUES` múltiples deberá dividir el lote según columnas y parámetros totales, respetando el límite de 2.100 parámetros y el de filas de esa sintaxis. No prometer un solo viaje para 1.000 filas con múltiples columnas parametrizadas. TVP será la variante obligatoria de un solo envío DML; `SqlBulkCopy` seguirá como ampliación independiente.

### Listas de IDs: cardinalidad y caché de planes

Ambos métodos devolverán los mismos `ProductDto`, ordenados por `Id`, sin repetir filas por IDs duplicados. Preparar las listas fuera del método medido. Usar 10 y 100 IDs distintos existentes para rendimiento; comprobar también listas vacías, duplicados, ausentes y mezclas en las pruebas de corrección.

En EF Core 10, la traducción predeterminada usa parámetros escalares y puede rellenar la lista repitiendo valores para reducir formas distintas de SQL. Añadir una variante EF con traducción JSON/`OPENJSON` mediante la configuración soportada por la versión fijada; documentar el modo efectivo. Fuente: [traducción de colecciones en EF Core 10](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-10.0/whatsnew#improved-translation-for-parameterized-collection).

No asumir que valores distintos contaminan la caché: con expansión parametrizada, la forma puede mantenerse a cardinalidad fija. Realizar una pasada diagnóstica separada con secuencias reproducibles: primero cambiar valores manteniendo longitud, luego variar longitudes de 1 a 100. Registrar opciones de expansión/relleno de Dapper y EF, SQL normalizado, cantidad real de parámetros, planes reutilizados, compilaciones y filas estimadas frente a reales. Correlacionar las consultas del experimento con Query Store o las DMV; no deducir reutilización únicamente del texto SQL ni vaciar la caché global. Los casos de 10 y 100 IDs por sí solos no demuestran el efecto sobre la caché.

Para aislar optimizaciones, comenzar con EF sin pooling; agregar después consulta compilada, pooling y finalmente ambas. Crear el delegado compilado fuera del método medido. El pooling de contextos es distinto del pooling de conexiones. Una proyección que solo devuelve valores DTO no rastrea entidades; medir tracking sobre entidades completas. Referencia: [rendimiento avanzado de EF Core](https://learn.microsoft.com/en-us/ef/core/performance/advanced-performance-topics).

La variante SQL utilizará parámetros, sin concatenar valores, y consumirá todo el resultado antes de terminar. Referencia: [consultas SQL en EF Core](https://learn.microsoft.com/en-us/ef/core/querying/sql-queries).

## 7. Protocolo para una comparación justa

### Frontera de medición

La medición principal incluirá crear/adquirir y liberar el contexto o conexión por operación, abrir la conexión desde el pool, ejecutar SQL y materializar el resultado. EF no reutilizará un contexto entre invocaciones. Las opciones y factories se prepararán fuera del método medido.

Usar APIs asíncronas en ambos lados, misma cadena de conexión, timeout, aislamiento y política de reintentos. No usar `FindAsync` para introducir aciertos en la caché del contexto. Devolver el resultado desde cada benchmark y esperar toda operación asíncrona.

Crear esquema, generar datos, validar equivalencia y escribir logs quedan fuera del tiempo medido. El SQL y los planes de ejecución se capturarán en una pasada diagnóstica separada: diferencias de planes, índices o viajes a SQL Server explican costo total, no solo costo del ORM.

### Lecturas y entorno

- Ejecutar Release sin depurador y sin otros benchmarks simultáneos. Mantener recursos, energía y carga del host estables.
- Usar calentamiento para JIT, modelo EF, consultas y cachés de SQL Server. Reportar explícitamente “estado caliente”; no vaciar cachés entre métodos.
- Empezar con la calibración de BenchmarkDotNet y revisar sus advertencias de duración y variabilidad. El modo Smoke valida ejecución, no sirve para sacar conclusiones.
- Repetir las corridas publicables al menos tres veces con el mismo manifiesto, alternando el orden de las familias mediante el script para detectar deriva temporal.

Estas decisiones siguen las [buenas prácticas de BenchmarkDotNet](https://benchmarkdotnet.org/articles/guides/good-practices.html).

### Presupuesto de ejecución

La matriz completa multiplica familias, variantes y parámetros, y cada corrida publicable se repite tres veces. Al cerrar la fase 3, medir la duración por caso con los dos escenarios implementados y proyectar el total de la matriz. Con esa proyección, fijar un presupuesto por corrida y decidir qué combinaciones se recortan antes de implementar las fases 4 y 5.

Orden de recorte propuesto: primero combinaciones de parámetros redundantes (por ejemplo, offset y tamaño de página cruzados), luego la escalera de optimizaciones de EF fuera de las familias por ID y página. No recortar reduciendo iteraciones por debajo de lo que BenchmarkDotNet considera estable. Registrar en el informe qué combinaciones se excluyeron y por qué.

### Escrituras y restauración

Las escrituras tendrán una configuración propia: `InvocationCount=1` y `UnrollFactor=1`. Antes de cada iteración se restaurará una partición de datos reservada, con cantidades y valores iniciales conocidos.

El control transaccional depende de la familia:

- Insert individual y operaciones por conjunto: una sola sentencia en autocommit, sin transacción explícita en ningún lado. Es el comportamiento predeterminado de ambos: desde EF Core 7, `SaveChangesAsync` no abre una transacción cuando envía una única sentencia. Forzarla agregaría viajes de inicio y commit que diluyen la diferencia medida. Fuente: [novedades de EF Core 7](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-7.0/whatsnew#unneeded-transactions-are-eliminated).
- Update individual: el SELECT y el UPDATE se ejecutan sin transacción explícita en ambos lados; el UPDATE queda en autocommit.
- Lotes: una transacción única por lote, abierta y confirmada dentro de la invocación medida, de modo que el costo de commit quede incluido en las tres estrategias. Dapper la abrirá explícitamente; EF usará la que `SaveChangesAsync` crea para varias sentencias.

La pasada diagnóstica confirmará las operaciones transaccionales realmente enviadas por cada variante.

El setup restaurará filas eliminadas, revertirá valores modificados y retirará inserciones previas; para inserts, los IDs generados no tienen que ser iguales, pero sí la cardinalidad inicial y el contrato. Validar el resultado fuera del cronómetro y restaurar también tras fallos. La preparación se aplicará durante calentamiento y medición, sin sembrar toda la base por operación.

Las operaciones individuales pueden ser demasiado breves con este protocolo. Si hay ruido, aumentar muestras o definir un lote fijo de operaciones independientes por invocación, con su restauración y normalización explícitas. No presentar precisión falsa. BenchmarkDotNet advierte sobre estas limitaciones del [setup por iteración](https://benchmarkdotnet.org/articles/features/setup-and-cleanup.html).

## 8. Métricas y reporte

Activar `MemoryDiagnoser` y exportar Markdown, CSV y JSON. Registrar media, mediana, error, desviación, ratio contra Dapper, bytes asignados y colecciones GC. Las asignaciones corresponden al proceso cliente; no representan memoria de SQL Server ni memoria total residente. Referencia: [diagnosticadores de BenchmarkDotNet](https://benchmarkdotnet.org/articles/configs/diagnosers.html).

Cada informe tendrá:

- Commit o identificación del código, SDK/runtime, paquetes resueltos, SO, CPU, RAM, arquitectura y versión de Docker.
- Imagen y digest, versión/configuración de SQL Server, recursos asignados, tamaño del dataset y checksum.
- Comando ejecutado, configuración de BenchmarkDotNet, límites medidos, parámetros, fecha y resultados originales.
- SQL, metadatos de parámetros, comandos DML, operaciones transaccionales y viajes a la base obtenidos por separado; explicación de diferencias observadas.
- Para lotes, estrategia de envío, tamaño de batch y payload; para listas de IDs, modo de traducción, cardinalidad, relleno y evidencia de reutilización de planes.

Usar `ratio = tiempo variante / tiempo baseline Dapper`: mayor que 1 indica mayor tiempo de la variante en ese escenario. Para lotes, identificar `DapperLoop` como baseline y publicar además la comparación directa `EfSaveChanges / DapperTvp`. Publicar también diferencia absoluta y dispersión; una diferencia pequeña frente al ruido será “no concluyente”. No derivar p95 de solicitudes ni capacidad concurrente de estas mediciones secuenciales. Tampoco extrapolar un ganador universal a partir del promedio de operaciones diferentes.

## 9. Fases y criterios de salida

| Fase | Trabajo | Criterio de salida |
|---|---|---|
| 1. Esqueleto | Crear `.slnx`, proyectos, referencias y versiones fijadas | Restore y build Release satisfactorios |
| 2. Infraestructura | Compose, healthcheck, scripts, seed y perfiles | Base recreable con mismos conteos/checksum |
| 3. Primer corte | Implementar consultas por ID y página en ambos ORM y su piso ADO.NET; `scripts/benchmark.sh` con resolución de variables de entorno | Pruebas de equivalencia, primera corrida Smoke y presupuesto de ejecución proyectado |
| 4. Lecturas completas | Tracking por ID y por volumen, DTOs, compiladas, pooling, texto con DbString, listas de IDs, SQL idéntico y grafos | Equivalencia, metadatos de parámetros y diagnóstico de planes documentados |
| 5. Escrituras | Inserts, lotes secuenciales/TVP/EF, update/delete y restauración | Estado inicial repetible, efectos correctos, payload y viajes registrados, control transaccional verificado por familia |
| 6. Evidencia | Corridas Standard repetidas e informes | Artefactos reproducibles y conclusiones con límites |
| 7. Automatización | Alternancia de familias en el script y CI para build/pruebas/Smoke | Fallos funcionales detienen la ejecución; resultados archivados |

Las pruebas de integración comprobarán valores, ausencia de filas, orden, precisión decimal, páginas vacías, grafos sin duplicados, IDs generados y filas realmente modificadas. Incluir filtros de texto con Unicode y longitud límite, listas de IDs vacías/duplicadas/mixtas y lotes de 100/1.000 filas con contenido y atomicidad equivalentes en las tres estrategias. Validar contra valores esperados del seed, además de comparar ambos ORM. Desactivar paralelismo para pruebas que compartan datos mutables.

La CI compartida servirá para corrección y Smoke. Los umbrales de regresión de rendimiento se definirán únicamente después de tener una línea base estable en un host dedicado.

## 10. Comandos previstos

Los siguientes comandos son una guía para la implementación futura; todavía deben crearse los proyectos y el contrato CLI de la herramienta de base de datos.

```bash
dotnet new sln --name DapperVsEf --format slnx
dotnet new classlib --name DapperVsEf.Contracts --output src/DapperVsEf.Contracts --framework net10.0
dotnet new classlib --name DapperVsEf.Data --output src/DapperVsEf.Data --framework net10.0
dotnet new console --name DapperVsEf.Database --output tools/DapperVsEf.Database --framework net10.0
dotnet new console --name DapperVsEf.Benchmarks --output benchmarks/DapperVsEf.Benchmarks --framework net10.0
dotnet new xunit --name DapperVsEf.IntegrationTests --output tests/DapperVsEf.IntegrationTests --framework net10.0
dotnet sln DapperVsEf.slnx add src/*/*.csproj tools/*/*.csproj benchmarks/*/*.csproj tests/*/*.csproj
```

Después de configurar referencias, paquetes y variables de entorno:

```bash
docker compose up -d --wait
dotnet restore DapperVsEf.slnx --locked-mode
dotnet build DapperVsEf.slnx -c Release --no-restore
dotnet run -c Release --project tools/DapperVsEf.Database -- prepare --target tests --profile smoke
dotnet test DapperVsEf.slnx -c Release --no-build
dotnet run -c Release --project tools/DapperVsEf.Database -- prepare --target bench --profile standard
dotnet run -c Release --project benchmarks/DapperVsEf.Benchmarks -- --filter '*ReadById*'
docker compose stop
```

El primer restore de implementación generará los archivos de bloqueo; `--locked-mode` se usará desde entonces. `prepare` deberá verificar el esquema y perfil existentes y rechazar diferencias que requieran reset, sin borrar datos silenciosamente.

## 11. Checklist de aceptación final

- [ ] La solución `.slnx` compila con el SDK .NET 10 fijado.
- [ ] SQL Server inicia con Compose y su disponibilidad se comprueba mediante SQL.
- [ ] El seed y los índices son comunes a ambos ORM y reproducibles.
- [ ] Las pruebas confirman equivalencia funcional antes de medir.
- [ ] Cada benchmark declara su contrato, parámetros y frontera de medición.
- [ ] Las familias por ID y página incluyen el piso ADO.NET y el informe publica la sobrecarga absoluta de cada variante.
- [ ] El tracking se mide por ID y en lecturas de 1.000 y 10.000 entidades.
- [ ] Las escrituras de una sola sentencia corren en autocommit; solo los lotes usan transacción explícita.
- [ ] El presupuesto de ejecución está proyectado y las combinaciones excluidas quedan registradas.
- [ ] Los filtros de texto usan `DbString` y se verifican los metadatos efectivos de ambos ORM.
- [ ] Los lotes incluyen Dapper secuencial, Dapper TVP y EF; sus viajes y costos de preparación quedan documentados.
- [ ] Las listas de 10 y 100 IDs tienen resultados equivalentes y un diagnóstico separado de cardinalidad/caché de planes.
- [ ] Las escrituras comienzan desde un estado controlado y no degradan corridas posteriores.
- [ ] Se publican resultados originales, manifiesto del entorno y análisis por escenario.
- [ ] El informe contrasta las hipótesis del README sin anticipar el ganador.

El primer hito implementable comprende las fases 1 a 3: solución, contenedor, seed, script de ejecución y dos escenarios de lectura completos con su piso ADO.NET. A partir de esa base validada se amplía la matriz.
