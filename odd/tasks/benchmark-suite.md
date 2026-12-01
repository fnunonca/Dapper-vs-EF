# benchmark-suite

Objective: implement every phase of `PLAN-BENCHMARK.md` (EF Core 10 vs. Dapper on .NET 10 and SQL Server 2022) and email the results to the user.
Branch: `feat/benchmark-suite`. Delivery strategy: `exception-ok` (assumption: no pull request was requested; forecast ~4,000 authored lines, one lab deliverable). Test runner: `dotnet test DapperVsEf.slnx -c Release` (xUnit v3, integration tests against SQL Server in Docker).

## Specs

- S1. "arranca con todas las fases" — implement phases 1 to 7 of `PLAN-BENCHMARK.md` section 9, each with the exit criterion written in that table. Scope, matrix and protocol are the plan's sections 1 to 8; acceptance is the checklist in section 11.
- S2. "enviame los resultados por correo" / "a mi correo" — send the benchmark results by email with the Gmail connector to the user's own address.

## Tasks

- [x] T1 (S1, phase 1, inline) Solution skeleton, pinned SDK and packages. Commit: 3a23633. Evidence: locked restore and Release build, 0 warnings.
- [x] T2 (S1, phase 2, inline) Compose, SQL scripts, database tool, seed profiles. Commit: 3a23633. Evidence: two independently created Smoke databases report the same counts and checksum; `prepare` is idempotent and refuses a different profile without `--reset`.
- [x] T3 (S1, phase 3, inline) By-ID and page reads in ADO.NET, Dapper and EF; equivalence tests; `scripts/benchmark.sh`; Smoke run; projected budget. Commit: 3a23633. Evidence: 11 tests passed; Smoke run exit 0; budget in L8.
- [x] T4 (S1, phase 4, inline) Remaining read families and diagnostics pass. Commits: 11ba9f9, e020081. Evidence: 53 tests passed in total; `diagnostics.md` lists SQL, parameter declarations and plan-cache behavior.
- [x] T5 (S1, phase 5, inline) Write families, restore procedure, transactional diagnostics. Commit: ff353e2. Evidence: write tests passed; `verify` reports the prepared checksum after all write families ran.
- [x] T6 (S1, phase 6, inline) Repeated Standard runs, manifest and report. Commit: e52a830. Evidence: run `2026-12-01-standard` exit 0, three repetitions of 14 families, dataset checksum verified after the run; results and analysis in `docs/results/2026-12-01-standard/`.
- [x] T7 (S1, phase 7, inline) Family alternation in the script and CI workflow. Commits: e020081 (alternation), f169843 (CI). Pending proof: the workflow has not run on GitHub (nothing was pushed).
- [x] T8 (S2, inline) Email the results. Evidence: Gmail message `1a233e1cca9e32ef` sent on 2026-12-01 with analysis, report, diagnostics, manifest and raw exports attached.

Route evidence: no Writer trigger reason (units are sequential and share files), so every task is written inline.

## Log

- L1 (2026-12-01, user, verbatim): "revisemos los documentos y veamos si con lo que tenemos podemos iniciar un benchmark para comparar"
- L2 (2026-12-01, user, verbatim): "los resultados podemos enviarlos por correo con el mcp de gmail? en caso de ejecutarse las fases"
- L3 (2026-12-01, user, verbatim): "a mi correo, arranca con todas las fases y enviame los resultados por correo"
- L4 (2026-12-01) Environment: SDK 10.0.115, x86-64, 8 cores / 16 threads, Docker 29.10, image `mssql/server:2022-latest` already local (16.0.4325.4). Receipt-driven development is off (global), so no native review runs.
- L5 (2026-12-01) Pinned versions: EF Core 10.0.15, Dapper 2.1.100, BenchmarkDotNet 0.15.8, Microsoft.Data.SqlClient 6.1.7 (the version EF Core 10.0.15 depends on, shared with Dapper), xUnit v3 3.2.2 (4.x moved to Microsoft.Testing.Platform v2 only; 3.x keeps `dotnet test` on VSTest). `System.Security.Cryptography.Pkcs` pinned transitively to 10.0.13 because SqlClient alone resolved 9.0.11, which has known advisories.
- L6 (2026-12-01) Host port 14433 (14333 belongs to another stopped container). Container pinned to CPUs 0,1; runner to 2-7,10-15; SMT siblings 8,9 stay idle.
- L7 (2026-12-01) `.env.example` could not be written: the session's permission settings deny that path. The variables are documented in `docs/RUNNING.md` instead. The local `.env` had already been created from the shell before that denial was known.
- L8 (2026-12-01) Budget: a full-mode probe of `ProductByIdDto` took 329 s for 12 cases (~27 s per case). The matrix has ~96 cases: ~45 min per repetition, ~2 h 15 min for three. No combination was cut.
- L9 (2026-12-01) Design decisions not spelled out in the plan: page filter is `CategoryId`; volume reads use `Id <= N`; order status is `varchar(20)`; the write partition lives in reserved categories 9100-9401 with fixed IDs above 1,000,000,000 and is restored by `dbo.RestoreWritePartition`; identical SQL uses `SqlQueryRaw` with a named `SqlParameter` so the text matches Dapper's exactly; diagnostics use Extended Events filtered by Application Name.
- L11 (2026-12-01) Standard run: 4 h 57 min of benchmark time, not the ~2 h 15 min of L8. `DeleteSet` took 35 min per repetition and its result is invalid as a library comparison: `OrderItems.ProductId` has no index, so SQL Server scans 500,000 rows per deleted product to validate the foreign key (confirmed with the estimated plan). Follow-up: L13.
- L13 (2026-12-01) Index `IX_OrderItems_ProductId` added; run `2026-12-01-deleteset-indexed` (3 repetitions, exit 0, 53 tests passed, checksum verified): 100 rows 3.26 ms Dapper vs 4.27 ms EF, 1,000 rows 12.98 vs 13.77 ms, both inconclusive. Only `DeleteSet` was rerun; the other families keep the measurements taken without the index.
- L12 (2026-12-01, user, verbatim): "si, agregá el índice y volvé a correr DeleteSet"
- L10 (2026-12-01) Test-first exception: tests and implementation were written together and passed on the first run, so no RED was observed. The tests assert against values derived from the seed formulas, not only against the other ORM.
