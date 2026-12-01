# Diagnostic pass: SQL, parameters, transactions and round trips

Captured server-side with Extended Events (`rpc_completed`, `sql_batch_completed`, `sql_transaction`), one execution per variant after a warm-up execution. Not timed.

- Dapper list expansion padding (`SqlMapper.Settings.PadListExpansions`): `False`
- EF Core batch size (`MinBatchSize`/`MaxBatchSize`): provider defaults, not configured
- Requests = RPC and batch requests received. Explicit transaction requests (begin, commit) are additional round trips and are listed separately.

## Statements per variant

### ProductByIdDto

**AdoNet**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 74
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id = @Id`
  - Parameters: `@Id int`

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 74
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id = @Id`
  - Parameters: `@Id int`

**Ef**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 128
  - SQL: `SELECT TOP(2) [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] = @id`
  - Parameters: `@id int`

**EfCompiled**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 128
  - SQL: `SELECT TOP(2) [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] = @id`
  - Parameters: `@id int`

### ProductByIdEntity

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 74
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id = @Id`
  - Parameters: `@Id int`

**EfTracking**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 128
  - SQL: `SELECT TOP(2) [p].[Id], [p].[CategoryId], [p].[Name], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] = @id`
  - Parameters: `@id int`

**EfNoTracking**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 128
  - SQL: `SELECT TOP(2) [p].[Id], [p].[CategoryId], [p].[Name], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] = @id`
  - Parameters: `@id int`

### ProductsByName (100-character name)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 90
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Name = @Name ORDER BY Id`
  - Parameters: `@Name nvarchar(100)`

**Ef**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 143
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Name] = @name ORDER BY [p].[Id]`
  - Parameters: `@name nvarchar(100)`

### ProductsByIds (10)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 10 parameter(s), SQL length 146
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id IN (@Ids1,@Ids2,@Ids3,@Ids4,@Ids5,@Ids6,@Ids7,@Ids8,@Ids9,@Ids10) ORDER BY Id`
  - Parameters: `@Ids1 int,@Ids2 int,@Ids3 int,@Ids4 int,@Ids5 int,@Ids6 int,@Ids7 int,@Ids8 int,@Ids9 int,@Ids10 int`

**EfDefault**: 1 request(s); explicit transaction events: none

- x1, 10 parameter(s), SQL length 208
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] IN (@ids1, @ids2, @ids3, @ids4, @ids5, @ids6, @ids7, @ids8, @ids9, @ids10) ORDER BY [p].[Id]`
  - Parameters: `@ids1 int,@ids2 int,@ids3 int,@ids4 int,@ids5 int,@ids6 int,@ids7 int,@ids8 int,@ids9 int,@ids10 int`

**EfJson**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 217
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] IN (     SELECT [i].[value]     FROM OPENJSON(@ids) WITH ([value] int '$') AS [i] ) ORDER BY [p].[Id]`
  - Parameters: `@ids nvarchar(4000)`

### ProductsByIds (100)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 100 parameter(s), SQL length 777
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id IN (@Ids1,@Ids2,@Ids3,@Ids4,@Ids5,@Ids6,@Ids7,@Ids8,@Ids9,@Ids10,@Ids11,@Ids12,@Ids13,@Ids14,@Ids15,@Ids16,@Ids17,@Ids18,@Ids19,@Ids20,@Ids21,@Ids22,@Ids23,@Ids24,@Ids25,@Ids26,@Ids27,@Ids28,@Ids29,@Ids30,@Ids31,@Ids32,@Ids33,@Ids34,@Ids35,@Ids36,@Ids37,@Ids38,@Ids39,@Ids40,@Ids41,@Ids42,@Ids43,@Ids44,@Ids45,@Ids46,@Ids47,@Ids48,@Ids49,@Ids50,@Ids51,@Ids52,@Ids53,@Ids54,@Ids55,@Ids56,@Ids57,@Ids58,@Ids59,@Ids60,@Ids61,@Ids62,@Ids63,@Ids64,@Ids65,@Ids66,@Ids67,@Ids68,@Ids69,@Ids70,@Ids71,@Ids72,@Ids73,@Ids74,@Ids75,@Ids76,@Ids77,@Ids78,@Ids79,@Ids80,@Ids81,@Ids82,@Ids83,@Ids84,@Ids85,@Ids86,@Ids87,@Ids88,@Ids89,@Ids90,@Ids91 ... [777 characters]`
  - Parameters: `@Ids1 int,@Ids2 int,@Ids3 int,@Ids4 int,@Ids5 int,@Ids6 int,@Ids7 int,@Ids8 int,@Ids9 int,@Ids10 int,@Ids11 int,@Ids12 int,@Ids13 int,@Ids14 int,@Ids15 int,@Ids16 int,@Ids17 int,@Ids18 int,@Ids19 int,@Ids20 int,@Ids21 int,@Ids22 int,@Ids23 int,@Ids24 int,@Ids25 int,@Ids26 int,@Ids27 int,@Ids28 int,@Ids29 int,@Ids30 int,@Ids31 int,@Ids32 int,@Ids33 int,@Ids34 int,@Ids35 int,@Ids36 int,@Ids37 int,@Ids38 int,@Ids39 int,@Ids40 int,@Ids41 int,@Ids42 int,@Ids43 int,@Ids44 int,@Ids45 int,@Ids46 int,@Ids47 int,@Ids48 int,@Ids49 int,@Ids50 int,@Ids51 int,@Ids52 int,@Ids53 int,@Ids54 int,@Ids55 int,@Ids56 int,@Ids57 int,@Ids58 int,@Ids59 int,@Ids60 int,@Ids61 int,@Ids62 int,@Ids63 int,@Ids64 int,@Ids6 ... [1091 characters]`

**EfDefault**: 1 request(s); explicit transaction events: none

- x1, 100 parameter(s), SQL length 929
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] IN (@ids1, @ids2, @ids3, @ids4, @ids5, @ids6, @ids7, @ids8, @ids9, @ids10, @ids11, @ids12, @ids13, @ids14, @ids15, @ids16, @ids17, @ids18, @ids19, @ids20, @ids21, @ids22, @ids23, @ids24, @ids25, @ids26, @ids27, @ids28, @ids29, @ids30, @ids31, @ids32, @ids33, @ids34, @ids35, @ids36, @ids37, @ids38, @ids39, @ids40, @ids41, @ids42, @ids43, @ids44, @ids45, @ids46, @ids47, @ids48, @ids49, @ids50, @ids51, @ids52, @ids53, @ids54, @ids55, @ids56, @ids57, @ids58, @ids59, @ids60, @ids61, @ids62, @ids63, @ids64, @ids65, @ids66, @ids67, @ids68, @ids69, @ids70, @ids71, @ids72, @ids73, @ids7 ... [929 characters]`
  - Parameters: `@ids1 int,@ids2 int,@ids3 int,@ids4 int,@ids5 int,@ids6 int,@ids7 int,@ids8 int,@ids9 int,@ids10 int,@ids11 int,@ids12 int,@ids13 int,@ids14 int,@ids15 int,@ids16 int,@ids17 int,@ids18 int,@ids19 int,@ids20 int,@ids21 int,@ids22 int,@ids23 int,@ids24 int,@ids25 int,@ids26 int,@ids27 int,@ids28 int,@ids29 int,@ids30 int,@ids31 int,@ids32 int,@ids33 int,@ids34 int,@ids35 int,@ids36 int,@ids37 int,@ids38 int,@ids39 int,@ids40 int,@ids41 int,@ids42 int,@ids43 int,@ids44 int,@ids45 int,@ids46 int,@ids47 int,@ids48 int,@ids49 int,@ids50 int,@ids51 int,@ids52 int,@ids53 int,@ids54 int,@ids55 int,@ids56 int,@ids57 int,@ids58 int,@ids59 int,@ids60 int,@ids61 int,@ids62 int,@ids63 int,@ids64 int,@ids6 ... [1091 characters]`

**EfJson**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 217
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] IN (     SELECT [i].[value]     FROM OPENJSON(@ids) WITH ([value] int '$') AS [i] ) ORDER BY [p].[Id]`
  - Parameters: `@ids nvarchar(4000)`

### ProductPage (size 20, offset 1000)

**AdoNet**: 1 request(s); explicit transaction events: none

- x1, 3 parameter(s), SQL length 153
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE CategoryId = @CategoryId ORDER BY Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY`
  - Parameters: `@CategoryId int,@Offset int,@PageSize int`

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 3 parameter(s), SQL length 153
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE CategoryId = @CategoryId ORDER BY Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY`
  - Parameters: `@CategoryId int,@Offset int,@PageSize int`

**Ef**: 1 request(s); explicit transaction events: none

- x1, 3 parameter(s), SQL length 195
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[CategoryId] = @categoryId ORDER BY [p].[Id] OFFSET @p ROWS FETCH NEXT @p2 ROWS ONLY`
  - Parameters: `@categoryId int,@p int,@p2 int`

**EfCompiled**: 1 request(s); explicit transaction events: none

- x1, 3 parameter(s), SQL length 206
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[CategoryId] = @categoryId ORDER BY [p].[Id] OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY`
  - Parameters: `@categoryId int,@offset int,@pageSize int`

### VolumeDto (1000)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 90
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id <= @MaxId ORDER BY Id`
  - Parameters: `@MaxId int`

**Ef**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 143
  - SQL: `SELECT [p].[Id], [p].[Name], [p].[CategoryId], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] <= @maxId ORDER BY [p].[Id]`
  - Parameters: `@maxId int`

### VolumeEntity (1000)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 90
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id <= @MaxId ORDER BY Id`
  - Parameters: `@MaxId int`

**EfTracking**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 143
  - SQL: `SELECT [p].[Id], [p].[CategoryId], [p].[Name], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] <= @maxId ORDER BY [p].[Id]`
  - Parameters: `@maxId int`

**EfNoTracking**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 143
  - SQL: `SELECT [p].[Id], [p].[CategoryId], [p].[Name], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] <= @maxId ORDER BY [p].[Id]`
  - Parameters: `@maxId int`

### IdenticalSqlById

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 74
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id = @Id`
  - Parameters: `@Id int`

**EfSqlQuery**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 75
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id = @Id `
  - Parameters: `@Id int`

### IdenticalSqlPage

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 3 parameter(s), SQL length 153
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE CategoryId = @CategoryId ORDER BY Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY`
  - Parameters: `@CategoryId int,@Offset int,@PageSize int`

**EfSqlQuery**: 1 request(s); explicit transaction events: none

- x1, 3 parameter(s), SQL length 154
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE CategoryId = @CategoryId ORDER BY Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY `
  - Parameters: `@CategoryId int,@Offset int,@PageSize int`

### OrderWithItems (100)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 220
  - SQL: `SELECT o.Id, o.CustomerId, o.CreatedAt, o.Status, i.Id, i.OrderId, i.ProductId, i.Quantity, i.UnitPrice FROM dbo.Orders AS o LEFT JOIN dbo.OrderItems AS i ON i.OrderId = o.Id WHERE o.Id <= @MaxOrderId ORDER BY o.Id, i.Id`
  - Parameters: `@MaxOrderId int`

**EfInclude**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 296
  - SQL: `SELECT [o].[Id], [o].[CreatedAt], [o].[CustomerId], [o].[Status], [o0].[Id], [o0].[OrderId], [o0].[ProductId], [o0].[Quantity], [o0].[UnitPrice] FROM [dbo].[Orders] AS [o] LEFT JOIN [dbo].[OrderItems] AS [o0] ON [o].[Id] = [o0].[OrderId] WHERE [o].[Id] <= @maxOrderId ORDER BY [o].[Id], [o0].[Id]`
  - Parameters: `@maxOrderId int`

**EfSplit**: 2 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 139
  - SQL: `SELECT [o].[Id], [o].[CreatedAt], [o].[CustomerId], [o].[Status] FROM [dbo].[Orders] AS [o] WHERE [o].[Id] <= @maxOrderId ORDER BY [o].[Id]`
  - Parameters: `@maxOrderId int`
- x1, 1 parameter(s), SQL length 248
  - SQL: `SELECT [o0].[Id], [o0].[OrderId], [o0].[ProductId], [o0].[Quantity], [o0].[UnitPrice], [o].[Id] FROM [dbo].[Orders] AS [o] INNER JOIN [dbo].[OrderItems] AS [o0] ON [o].[Id] = [o0].[OrderId] WHERE [o].[Id] <= @maxOrderId ORDER BY [o].[Id], [o0].[Id]`
  - Parameters: `@maxOrderId int`

### InsertSingle

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 4 parameter(s), SQL length 120
  - SQL: `INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) OUTPUT INSERTED.Id VALUES (@Name, @CategoryId, @Price, @Stock)`
  - Parameters: `@Name nvarchar(100),@CategoryId int,@Price decimal(18,2),@Stock int`

**Ef**: 1 request(s); explicit transaction events: none

- x1, 4 parameter(s), SQL length 167
  - SQL: `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; INSERT INTO [dbo].[Products] ([CategoryId], [Name], [Price], [Stock]) OUTPUT INSERTED.[Id] VALUES (@p0, @p1, @p2, @p3); `
  - Parameters: `@p0 int,@p1 nvarchar(100),@p2 decimal(18,2),@p3 int`

### InsertBatch (100)

**DapperLoop**: 100 request(s); explicit transaction events: Begin x1, Commit x1

- x100, 4 parameter(s), SQL length 101
  - SQL: `INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) VALUES (@Name, @CategoryId, @Price, @Stock)`
  - Parameters: `@Name nvarchar(100),@CategoryId int,@Price decimal(18,2),@Stock int`

**DapperTvp**: 1 request(s); explicit transaction events: Begin x1, Commit x1

- x1, 1 parameter(s), SQL length 159
  - SQL: `[table-valued parameter payload] INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) SELECT Name, CategoryId, Price, Stock FROM @Rows; SELECT @@ROWCOUNT;`
  - Parameters: `@Rows [dbo].[ProductInsertType] READONLY`

**EfSaveChanges**: 3 request(s); explicit transaction events: Begin x1, Commit x1

- x2, 168 parameter(s), SQL length 1618
  - SQL: `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; MERGE [dbo].[Products] USING ( VALUES (@p0, @p1, @p2, @p3, 0), (@p4, @p5, @p6, @p7, 1), (@p8, @p9, @p10, @p11, 2), (@p12, @p13, @p14, @p15, 3), (@p16, @p17, @p18, @p19, 4), (@p20, @p21, @p22, @p23, 5), (@p24, @p25, @p26, @p27, 6), (@p28, @p29, @p30, @p31, 7), (@p32, @p33, @p34, @p35, 8), (@p36, @p37, @p38, @p39, 9), (@p40, @p41, @p42, @p43, 10), (@p44, @p45, @p46, @p47, 11), (@p48, @p49, @p50, @p51, 12), (@p52, @p53, @p54, @p55, 13), (@p56, @p57, @p58, @p59, 14), (@p60, @p61, @p62, @p63, 15), (@p64, @p65, @p66, @p67, 16), (@p68, @p69, @p70, @p71, 17), (@p72, @p73, @p74, @p75, 18), (@p76, @p77, @p78, @p79, 19), (@p80, @p81, @p82, @p83, 20), (@p84 ... [1618 characters]`
  - Parameters: `@p0 int,@p1 nvarchar(100),@p2 decimal(18,2),@p3 int,@p4 int,@p5 nvarchar(100),@p6 decimal(18,2),@p7 int,@p8 int,@p9 nvarchar(100),@p10 decimal(18,2),@p11 int,@p12 int,@p13 nvarchar(100),@p14 decimal(18,2),@p15 int,@p16 int,@p17 nvarchar(100),@p18 decimal(18,2),@p19 int,@p20 int,@p21 nvarchar(100),@p22 decimal(18,2),@p23 int,@p24 int,@p25 nvarchar(100),@p26 decimal(18,2),@p27 int,@p28 int,@p29 nvarchar(100),@p30 decimal(18,2),@p31 int,@p32 int,@p33 nvarchar(100),@p34 decimal(18,2),@p35 int,@p36 int,@p37 nvarchar(100),@p38 decimal(18,2),@p39 int,@p40 int,@p41 nvarchar(100),@p42 decimal(18,2),@p43 int,@p44 int,@p45 nvarchar(100),@p46 decimal(18,2),@p47 int,@p48 int,@p49 nvarchar(100),@p50 decim ... [2409 characters]`
- x1, 64 parameter(s), SQL length 770
  - SQL: `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; MERGE [dbo].[Products] USING ( VALUES (@p0, @p1, @p2, @p3, 0), (@p4, @p5, @p6, @p7, 1), (@p8, @p9, @p10, @p11, 2), (@p12, @p13, @p14, @p15, 3), (@p16, @p17, @p18, @p19, 4), (@p20, @p21, @p22, @p23, 5), (@p24, @p25, @p26, @p27, 6), (@p28, @p29, @p30, @p31, 7), (@p32, @p33, @p34, @p35, 8), (@p36, @p37, @p38, @p39, 9), (@p40, @p41, @p42, @p43, 10), (@p44, @p45, @p46, @p47, 11), (@p48, @p49, @p50, @p51, 12), (@p52, @p53, @p54, @p55, 13), (@p56, @p57, @p58, @p59, 14), (@p60, @p61, @p62, @p63, 15)) AS i ([CategoryId], [Name], [Price], [Stock], _Position) ON 1=0 WHEN NOT MATCHED THEN INSERT ([CategoryId], [Name], [Price], [Stock]) VALUES (i.[CategoryId ... [770 characters]`
  - Parameters: `@p0 int,@p1 nvarchar(100),@p2 decimal(18,2),@p3 int,@p4 int,@p5 nvarchar(100),@p6 decimal(18,2),@p7 int,@p8 int,@p9 nvarchar(100),@p10 decimal(18,2),@p11 int,@p12 int,@p13 nvarchar(100),@p14 decimal(18,2),@p15 int,@p16 int,@p17 nvarchar(100),@p18 decimal(18,2),@p19 int,@p20 int,@p21 nvarchar(100),@p22 decimal(18,2),@p23 int,@p24 int,@p25 nvarchar(100),@p26 decimal(18,2),@p27 int,@p28 int,@p29 nvarchar(100),@p30 decimal(18,2),@p31 int,@p32 int,@p33 nvarchar(100),@p34 decimal(18,2),@p35 int,@p36 int,@p37 nvarchar(100),@p38 decimal(18,2),@p39 int,@p40 int,@p41 nvarchar(100),@p42 decimal(18,2),@p43 int,@p44 int,@p45 nvarchar(100),@p46 decimal(18,2),@p47 int,@p48 int,@p49 nvarchar(100),@p50 decim ... [885 characters]`

### InsertBatch (1000)

**DapperLoop**: 1000 request(s); explicit transaction events: Begin x1, Commit x1

- x1000, 4 parameter(s), SQL length 101
  - SQL: `INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) VALUES (@Name, @CategoryId, @Price, @Stock)`
  - Parameters: `@Name nvarchar(100),@CategoryId int,@Price decimal(18,2),@Stock int`

**DapperTvp**: 1 request(s); explicit transaction events: Begin x1, Commit x1

- x1, 1 parameter(s), SQL length 159
  - SQL: `[table-valued parameter payload] INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) SELECT Name, CategoryId, Price, Stock FROM @Rows; SELECT @@ROWCOUNT;`
  - Parameters: `@Rows [dbo].[ProductInsertType] READONLY`

**EfSaveChanges**: 24 request(s); explicit transaction events: Begin x1, Commit x1

- x23, 168 parameter(s), SQL length 1618
  - SQL: `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; MERGE [dbo].[Products] USING ( VALUES (@p0, @p1, @p2, @p3, 0), (@p4, @p5, @p6, @p7, 1), (@p8, @p9, @p10, @p11, 2), (@p12, @p13, @p14, @p15, 3), (@p16, @p17, @p18, @p19, 4), (@p20, @p21, @p22, @p23, 5), (@p24, @p25, @p26, @p27, 6), (@p28, @p29, @p30, @p31, 7), (@p32, @p33, @p34, @p35, 8), (@p36, @p37, @p38, @p39, 9), (@p40, @p41, @p42, @p43, 10), (@p44, @p45, @p46, @p47, 11), (@p48, @p49, @p50, @p51, 12), (@p52, @p53, @p54, @p55, 13), (@p56, @p57, @p58, @p59, 14), (@p60, @p61, @p62, @p63, 15), (@p64, @p65, @p66, @p67, 16), (@p68, @p69, @p70, @p71, 17), (@p72, @p73, @p74, @p75, 18), (@p76, @p77, @p78, @p79, 19), (@p80, @p81, @p82, @p83, 20), (@p84 ... [1618 characters]`
  - Parameters: `@p0 int,@p1 nvarchar(100),@p2 decimal(18,2),@p3 int,@p4 int,@p5 nvarchar(100),@p6 decimal(18,2),@p7 int,@p8 int,@p9 nvarchar(100),@p10 decimal(18,2),@p11 int,@p12 int,@p13 nvarchar(100),@p14 decimal(18,2),@p15 int,@p16 int,@p17 nvarchar(100),@p18 decimal(18,2),@p19 int,@p20 int,@p21 nvarchar(100),@p22 decimal(18,2),@p23 int,@p24 int,@p25 nvarchar(100),@p26 decimal(18,2),@p27 int,@p28 int,@p29 nvarchar(100),@p30 decimal(18,2),@p31 int,@p32 int,@p33 nvarchar(100),@p34 decimal(18,2),@p35 int,@p36 int,@p37 nvarchar(100),@p38 decimal(18,2),@p39 int,@p40 int,@p41 nvarchar(100),@p42 decimal(18,2),@p43 int,@p44 int,@p45 nvarchar(100),@p46 decimal(18,2),@p47 int,@p48 int,@p49 nvarchar(100),@p50 decim ... [2409 characters]`
- x1, 136 parameter(s), SQL length 1346
  - SQL: `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; MERGE [dbo].[Products] USING ( VALUES (@p0, @p1, @p2, @p3, 0), (@p4, @p5, @p6, @p7, 1), (@p8, @p9, @p10, @p11, 2), (@p12, @p13, @p14, @p15, 3), (@p16, @p17, @p18, @p19, 4), (@p20, @p21, @p22, @p23, 5), (@p24, @p25, @p26, @p27, 6), (@p28, @p29, @p30, @p31, 7), (@p32, @p33, @p34, @p35, 8), (@p36, @p37, @p38, @p39, 9), (@p40, @p41, @p42, @p43, 10), (@p44, @p45, @p46, @p47, 11), (@p48, @p49, @p50, @p51, 12), (@p52, @p53, @p54, @p55, 13), (@p56, @p57, @p58, @p59, 14), (@p60, @p61, @p62, @p63, 15), (@p64, @p65, @p66, @p67, 16), (@p68, @p69, @p70, @p71, 17), (@p72, @p73, @p74, @p75, 18), (@p76, @p77, @p78, @p79, 19), (@p80, @p81, @p82, @p83, 20), (@p84 ... [1346 characters]`
  - Parameters: `@p0 int,@p1 nvarchar(100),@p2 decimal(18,2),@p3 int,@p4 int,@p5 nvarchar(100),@p6 decimal(18,2),@p7 int,@p8 int,@p9 nvarchar(100),@p10 decimal(18,2),@p11 int,@p12 int,@p13 nvarchar(100),@p14 decimal(18,2),@p15 int,@p16 int,@p17 nvarchar(100),@p18 decimal(18,2),@p19 int,@p20 int,@p21 nvarchar(100),@p22 decimal(18,2),@p23 int,@p24 int,@p25 nvarchar(100),@p26 decimal(18,2),@p27 int,@p28 int,@p29 nvarchar(100),@p30 decimal(18,2),@p31 int,@p32 int,@p33 nvarchar(100),@p34 decimal(18,2),@p35 int,@p36 int,@p37 nvarchar(100),@p38 decimal(18,2),@p39 int,@p40 int,@p41 nvarchar(100),@p42 decimal(18,2),@p43 int,@p44 int,@p45 nvarchar(100),@p46 decimal(18,2),@p47 int,@p48 int,@p49 nvarchar(100),@p50 decim ... [1929 characters]`

### UpdateSingle

**Dapper**: 2 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 74
  - SQL: `SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id = @Id`
  - Parameters: `@Id int`
- x1, 2 parameter(s), SQL length 53
  - SQL: `UPDATE dbo.Products SET Price = @Price WHERE Id = @Id`
  - Parameters: `@Price decimal(18,2),@Id int`

**Ef**: 2 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 128
  - SQL: `SELECT TOP(2) [p].[Id], [p].[CategoryId], [p].[Name], [p].[Price], [p].[Stock] FROM [dbo].[Products] AS [p] WHERE [p].[Id] = @id`
  - Parameters: `@id int`
- x1, 2 parameter(s), SQL length 116
  - SQL: `SET IMPLICIT_TRANSACTIONS OFF; SET NOCOUNT ON; UPDATE [dbo].[Products] SET [Price] = @p0 OUTPUT 1 WHERE [Id] = @p1; `
  - Parameters: `@p1 int,@p0 decimal(18,2)`

### UpdateSet (100)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 2 parameter(s), SQL length 77
  - SQL: `UPDATE dbo.Products SET Price = Price + @Delta WHERE CategoryId = @CategoryId`
  - Parameters: `@Delta decimal(18,2),@CategoryId int`

**Ef**: 1 request(s); explicit transaction events: none

- x1, 2 parameter(s), SQL length 115
  - SQL: `UPDATE [p] SET [p].[Price] = [p].[Price] + @delta FROM [dbo].[Products] AS [p] WHERE [p].[CategoryId] = @categoryId`
  - Parameters: `@delta decimal(18,2),@categoryId int`

### DeleteSet (100)

**Dapper**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 55
  - SQL: `DELETE FROM dbo.Products WHERE CategoryId = @CategoryId`
  - Parameters: `@CategoryId int`

**Ef**: 1 request(s); explicit transaction events: none

- x1, 1 parameter(s), SQL length 81
  - SQL: `DELETE FROM [p] FROM [dbo].[Products] AS [p] WHERE [p].[CategoryId] = @categoryId`
  - Parameters: `@categoryId int`

## ID lists: cardinality and plan cache

Cached plans and use counts come from `sys.dm_exec_cached_plans` for this database after each sequence; estimated and actual rows come from the `query_post_execution_showplan` event of each execution.

| Variant | Sequence | Executions | Distinct SQL texts | Parameters (min-max) | Cached plans | Plan uses | Cache size (KB) | Estimated rows (min-max) | Actual rows (min-max) |
|---|---|---:|---:|---|---:|---:|---:|---|---|
| Dapper | same length (10 IDs), 20 different value sets | 20 | 1 | 10 | 1 | 20 | 88 | 9.91 | 10 |
| Dapper | lengths 1 to 100, one execution each | 100 | 100 | 1-100 | 100 | 100 | 23856 | 1-99.13 | 1-100 |
| EfDefault | same length (10 IDs), 20 different value sets | 20 | 1 | 10 | 1 | 20 | 88 | 9.91 | 10 |
| EfDefault | lengths 1 to 100, one execution each | 100 | 15 | 1-100 | 15 | 100 | 2872 | 1-90.2 | 1-100 |
| EfJson | same length (10 IDs), 20 different value sets | 20 | 1 | 1 | 1 | 20 | 48 | 7.07 | 10 |
| EfJson | lengths 1 to 100, one execution each | 100 | 1 | 1 | 1 | 100 | 48 | 7.07 | 1-100 |
