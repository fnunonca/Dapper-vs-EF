# Run manifest: 2026-12-01-standard

## Run

- Date (UTC): 2026-12-01T18:12:23Z
- Command: `scripts/benchmark.sh --mode full --profile standard --runs 3`
- Mode: full (smoke = one invocation per case, not comparable; full = BenchmarkDotNet default job)
- Repetitions: 3, family order rotated by one position per repetition
- Families, first repetition order: ProductByIdDto ProductByIdEntity ProductsByName ProductsByIds ProductPage VolumeDto VolumeEntity IdenticalSql OrderWithItems InsertSingle InsertBatch UpdateSingle UpdateSet DeleteSet
- Code: commit `e020081fcad0adb5fe9c78c027552c666d0b6903` (with uncommitted changes)

## Measurement

- BenchmarkDotNet default job for reads (automatic pilot, warm-up and iteration counts); writes use InvocationCount=1 and UnrollFactor=1 with the reserved partition restored before every iteration.
- Release build, no debugger, families executed sequentially. Warm state: JIT, EF model, query caches and SQL Server caches are warmed and never flushed between methods.
- Measured boundary: create or acquire and dispose the context or connection, open it from the pool, execute and materialize the full result.
- MemoryDiagnoser reports allocations of the client process only; not SQL Server memory.
- Runner CPU affinity: `2-7,10-15`

## Client

- SDK: 10.0.115
- Runtime: Microsoft.NETCore.App 10.0.15
- OS: Linux Mint 22.1, kernel 7.0.0-44-generic, x86_64
- CPU: AMD Ryzen 7 8745HS w/ Radeon 780M Graphics, 16 logical CPUs
- CPU governor: powersave
- RAM: 25 GiB total
- Docker: 29.10.1, Compose 5.8.1

## Packages (resolved)

- DapperVsEf.Data: Dapper 2.1.100
- DapperVsEf.Data: Microsoft.Data.SqlClient 6.1.7
- DapperVsEf.Data: Microsoft.EntityFrameworkCore.SqlServer 10.0.15
- DapperVsEf.Data: System.Security.Cryptography.Pkcs 10.0.13
- DapperVsEf.Benchmarks: BenchmarkDotNet 0.15.8
- DapperVsEf.Benchmarks: Dapper 2.1.100
- DapperVsEf.Benchmarks: Microsoft.Data.SqlClient 6.1.7
- DapperVsEf.Benchmarks: Microsoft.EntityFrameworkCore.SqlServer 10.0.15
- DapperVsEf.Benchmarks: System.Security.Cryptography.Pkcs 10.0.13

## SQL Server container

- Image: `mcr.microsoft.com/mssql/server@sha256:4525e3efac9f3e241cb003bb2ff2a82818b502f37e12049d788b1a9fa7e13b7f`
- CPUs (cpuset): `0,1`
- Memory limit: 4096 MiB
- Runner and container share the host; they are pinned to disjoint CPUs.

- database: DapperVsEfBench
- version: Microsoft SQL Server 2022 (RTM-CU28) (KB5125472) - 16.0.4325.4 (X64)  	Nov  4 2026 14:09:11  	Copyright (C) 2022 Microsoft Corporation 	Developer Edition (64-bit) on Linux (Ubuntu 22.04.5 LTS) <X64>
- compatibilityLevel: 160
- recoveryModel: SIMPLE
- maxServerMemoryMb: 2147483647
- visibleCpus: 2
- visibleMemoryMb: 3072
- profile: standard
- seed: 42
- schemaHash: 4cef222c025e365c3f00d98ca521feab45f97d255b4287303ad94aaeebf1abda
- checksum: customers=10000:1458468346;products=102201:-530727245;orders=100000:-106394312;orderItems=500000:1784344206
- currentChecksum: customers=10000:1458468346;products=102201:-530727245;orders=100000:-106394312;orderItems=500000:1784344206
