# Running the benchmark lab

The lab measures equivalent data-access operations in ADO.NET, Dapper and EF Core 10 against SQL Server 2022 in Docker. The design and its rules are in [PLAN-BENCHMARK.md](../PLAN-BENCHMARK.md).

## Requirements

- .NET SDK 10.0.115 (pinned in `global.json`).
- Docker with Compose, on an x86-64 host.
- Bash, Python 3 and `taskset` (optional, for CPU pinning).

## One-time setup

Create a `.env` file at the repository root. Git ignores it; never commit real credentials.

| Variable | Purpose | Default |
|---|---|---|
| `MSSQL_SA_PASSWORD` | Password of the `sa` login of the lab container. Required. | none |
| `MSSQL_HOST_PORT` | Host port bound to `127.0.0.1`. | `14433` |
| `MSSQL_CPUSET` | Logical CPUs given to the SQL Server container. | `0,1` |
| `RUNNER_CPUSET` | Logical CPUs for the benchmark runner. Must not overlap `MSSQL_CPUSET`. | not pinned |

`scripts/env.sh` loads `.env` and exports `BENCHMARK_CONNECTION_STRING` and `TEST_CONNECTION_STRING` for the tools, the tests and the BenchmarkDotNet child processes. Compose reading `.env` does not export anything to .NET processes. The connection strings use `Encrypt=True;TrustServerCertificate=True`, which is a lab-only setting for the container's self-signed certificate.

## Run

```bash
# Validate everything end to end. Every case runs once; the numbers are not comparable.
scripts/benchmark.sh --mode smoke --profile smoke

# Publishable run: BenchmarkDotNet calibration, Standard dataset, three repetitions.
scripts/benchmark.sh --mode full --profile standard --runs 3 --reset
```

The script starts the container, restores in locked mode, builds in Release, prepares the tests database, runs the integration tests, prepares the benchmark database, runs each family sequentially, runs the diagnostic pass and writes the report. It stops at the first functional failure.

| Option | Meaning |
|---|---|
| `--mode smoke\|full` | `smoke` validates execution; `full` measures. |
| `--profile smoke\|standard\|large` | Dataset size (see the plan, section 5). |
| `--runs N` | Repetitions. Each one rotates the family order by one position to expose drift over time. |
| `--families "A B"` | Subset of families, for example `"ProductByIdDto ProductPage"`. |
| `--reset` | Allows dropping and recreating the lab databases when their state differs from the request. Without it the script refuses and changes nothing. |
| `--skip-tests` | Skips the integration tests. |

A full Standard run of the whole matrix with three repetitions took 4 h 57 min on the reference machine (see `docs/results/2026-12-01-standard/`). About 1 h 45 min of that was the set-based delete family before `OrderItems (ProductId)` had an index; with the index that family takes about 30 seconds per repetition. Keep the machine otherwise idle while it runs.

## Output

Everything is written under `artifacts/runs/<run-id>/` (ignored by Git):

| File | Content |
|---|---|
| `report.md` | Per-family tables: mean of each repetition, noise, ratio against the Dapper baseline, absolute overhead over the ADO.NET floor, allocations. |
| `manifest.md` | Code commit, SDK, packages, host, container image and limits, SQL Server version, dataset counts and checksum. |
| `diagnostics.md` | SQL text, parameter declarations, transaction requests and round trips of every variant, and the plan-cache behavior of ID lists. Captured server-side with Extended Events. |
| `run-N/<family>/results/` | Original BenchmarkDotNet exports (Markdown, CSV, full JSON). |
| `durations.tsv` | Seconds per family and repetition. |

Selected runs are copied to `docs/results/`.

## Individual commands

```bash
source scripts/env.sh
docker compose up -d --wait

dotnet run -c Release --project tools/DapperVsEf.Database -- prepare --target tests --profile smoke
dotnet test DapperVsEf.slnx -c Release

dotnet run -c Release --project tools/DapperVsEf.Database -- prepare --target bench --profile standard
dotnet run -c Release --project tools/DapperVsEf.Database -- verify --target bench
dotnet run -c Release --project benchmarks/DapperVsEf.Benchmarks -- --filter '*ProductByIdDto*'
dotnet run -c Release --project benchmarks/DapperVsEf.Benchmarks -- diagnose --out artifacts/diagnostics

docker compose stop
```

The database tool only ever touches `DapperVsEfBench` (target `bench`) and `DapperVsEfTests` (target `tests`); it rejects a connection string that points anywhere else. `verify` fails when the data no longer matches the checksum recorded by `prepare`.

## Reading the results

- A ratio above 1 means the variant took longer than the Dapper baseline of that family and parameters. A difference below twice the noise is reported as inconclusive.
- The ADO.NET variant is a floor, not a contender: it estimates the cost of the round trip and the minimum read.
- Batch inserts compare complete sending strategies (sequential, TVP, provider batching), not only ORM overhead.
- Measurements are sequential with warm caches. They do not describe p95 latency, concurrency or cold start.
- Allocations are managed allocations of the client process, not SQL Server memory.
