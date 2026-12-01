# Benchmark report: 2026-12-01-deleteset-indexed

Repetitions: 3. Times are the mean per operation of each repetition and their average.

- **Ratio** = variant mean / baseline mean of the same family and parameters. Above 1 means the variant took longer in that scenario.
- **Noise** = the larger of the average within-repetition standard deviation and the standard deviation between repetitions.
- **vs. baseline** and **over AdoNet** are absolute differences. A difference below twice the noise of either side is **inconclusive**: no winner is named.
- **Allocated** is managed memory allocated by the client process per operation; it is not SQL Server memory nor resident memory.
- These are sequential measurements with warm caches. They say nothing about p95 latency or concurrent capacity, and averaging different operations into one winner is not valid.

## DeleteSet

**Rows=100** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 3.38 | 3.11 | 3.29 | 3.26 | 0.51 | 1.00 | n/a | 5.15 KB | 1.00 | 0.00 |
| Ef | 4.23 | 4.39 | 4.20 | 4.27 | 0.41 | 1.31 | +1.01 (inconclusive) | 129.93 KB | 25.24 | 0.00 |

**Rows=1000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 13.13 | 12.92 | 12.89 | 12.98 | 1.72 | 1.00 | n/a | 5.15 KB | 1.00 | 0.00 |
| Ef | 13.87 | 13.83 | 13.62 | 13.77 | 1.73 | 1.06 | +0.79 (inconclusive) | 129.46 KB | 25.15 | 0.00 |

## Execution time

Total benchmark time: 1 min 38 s over 3 family executions.

| Repetition | Family order |
|---:|---|
| 1 | DeleteSet (34 s) |
| 2 | DeleteSet (32 s) |
| 3 | DeleteSet (32 s) |
