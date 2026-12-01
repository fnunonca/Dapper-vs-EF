# benchmark-suite

Objective: implement every phase of `PLAN-BENCHMARK.md` (EF Core 10 vs. Dapper on .NET 10 and SQL Server 2022) and email the results to the user.
Branch: `feat/benchmark-suite`. Delivery strategy: `exception-ok` (assumption: no pull request was requested; forecast ~4,000 authored lines, one lab deliverable). Test runner: `dotnet test DapperVsEf.slnx -c Release` (xUnit v3, integration tests against SQL Server in Docker).

## Specs

- S1. "arranca con todas las fases" — implement phases 1 to 7 of `PLAN-BENCHMARK.md` section 9, each with the exit criterion written in that table. Scope, matrix and protocol are the plan's sections 1 to 8; acceptance is the checklist in section 11.
- S2. "enviame los resultados por correo" / "a mi correo" — send the benchmark results by email with the Gmail connector to the user's own address.

## Tasks

- [ ] T1 (S1, phase 1, inline) Solution skeleton, pinned SDK and packages. Commit:
- [ ] T2 (S1, phase 2, inline) Compose, SQL scripts, database tool, seed profiles. Commit:
- [ ] T3 (S1, phase 3, inline) By-ID and page reads in ADO.NET, Dapper and EF; equivalence tests; `scripts/benchmark.sh`; Smoke run; projected budget. Commit:
- [ ] T4 (S1, phase 4, inline) Remaining read families and diagnostics pass. Commit:
- [ ] T5 (S1, phase 5, inline) Write families, restore procedure, transactional diagnostics. Commit:
- [ ] T6 (S1, phase 6, inline) Repeated Standard runs, manifest and report. Commit:
- [ ] T7 (S1, phase 7, inline) Family alternation in the script and CI workflow. Commit:
- [ ] T8 (S2, inline) Email the results.

Route evidence: no Writer trigger reason (units are sequential and share files), so every task is written inline.

## Log

- L1 (2026-12-01, user, verbatim): "revisemos los documentos y veamos si con lo que tenemos podemos iniciar un benchmark para comparar"
- L2 (2026-12-01, user, verbatim): "los resultados podemos enviarlos por correo con el mcp de gmail? en caso de ejecutarse las fases"
- L3 (2026-12-01, user, verbatim): "a mi correo, arranca con todas las fases y enviame los resultados por correo"
- L4 (2026-12-01) Environment: SDK 10.0.115, x86-64, 8 cores / 16 threads, Docker 29.10, image `mssql/server:2022-latest` already local (16.0.4325.4). Receipt-driven development is off (global), so no native review runs.
- L5 (2026-12-01) Pinned versions: EF Core 10.0.15, Dapper 2.1.100, BenchmarkDotNet 0.15.8, Microsoft.Data.SqlClient 6.1.7 (the version EF Core 10.0.15 depends on, shared with Dapper), xUnit v3 3.2.2 (4.x moved to Microsoft.Testing.Platform v2 only; 3.x keeps `dotnet test` on VSTest).
- L6 (2026-12-01) Host port 14433 (14333 belongs to another stopped container). Container pinned to CPUs 0,1; runner to 2-7,10-15; SMT siblings 8,9 stay idle.
