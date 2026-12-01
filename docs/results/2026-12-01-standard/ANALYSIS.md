# Analysis: Standard run of 2026-12-01

EF Core 10.0.15 against Dapper 2.1.100 on .NET 10.0.15 and SQL Server 2022 CU28, Standard dataset (102,201 products, 100,000 orders, 500,000 order items), three repetitions of the whole matrix. The run took 4 h 57 min of benchmark time, finished with exit code 0, and the dataset checksum matched the prepared one after the last write family.

The numbers are in [report.md](report.md), the environment in [manifest.md](manifest.md), and the SQL each variant sent in [diagnostics.md](diagnostics.md). The original BenchmarkDotNet exports are in `benchmarkdotnet-exports.tar.gz`.

## Summary

- **EF Core with default usage costs about 0.15 to 0.19 ms more per query than Dapper.** On this lab, where the database is on the same host and a by-ID read takes 0.15 ms, that doubles the time (ratio 1.5 to 2.1).
- **That overhead is almost constant.** It does not grow with the result size up to 100 rows, so the ratio falls as the query gets heavier.
- **A compiled query plus context pooling removes most of it.** By-ID reads end within noise of Dapper (ratio 1.04 to 1.05); pages end 4% to 16% above.
- **Dapper adds nothing measurable over hand-written ADO.NET** in the two families that have that floor.
- **Change tracking is the largest single cost in the matrix.** Reading 10,000 tracked entities takes 3.65 times as long as Dapper and allocates 4.9 times the memory.
- **Batch inserts depend on the sending strategy, not on the library.** EF Core's batching beats a Dapper loop by 2.7 to 3.9 times; a table-valued parameter beats EF Core by 1.5 to 3.0 times.
- **The set-based delete family of this run does not measure the libraries.** SQL Server spent the time validating a foreign key that had no supporting index. A rerun with the index shows parity within noise (see Limits).

## README hypotheses against the measurements

| README claim | Result | Evidence |
|---|---|---|
| Single-row lookup: Dapper wins by fractions of a millisecond; EF Core closes nearly all the gap only with a compiled query and context pooling. | **Confirmed.** | Existing row: Dapper 156.9 μs, EF 314.2 μs (+157 μs), compiled and pooled 163.8 μs (+6.9 μs, inconclusive). Compiled alone still costs +116 μs and pooled alone +51 μs: both are needed. |
| Paginated lists with no tracking and a projection: tie, under 5% to 10% difference. | **Not confirmed for default usage.** | The EF variant already uses no tracking and a projection, and it is 52% to 105% slower (+172 to +190 μs). Only the compiled and pooled variant gets to 4% to 16%, and two of its four cases are inconclusive. |
| Complex object graphs: context-dependent; a split query can allocate less. | **Not observed.** | Dapper was faster and allocated less in both sizes. One order: single query 2.00 times, split query 2.99 times (two round trips). 100 orders: 2.40 and 2.13 times; EF allocated 2.0 to 2.3 times the memory. The graph here is one level deep with five items per order, so deeper graphs remain untested. |
| Single and batch inserts: Dapper wins by a significant margin, and EF Core allocates more. | **Partly confirmed.** | Allocation: confirmed (single insert 138 KB against 8.5 KB). Time of a single insert: 2.65 ms against 1.85 ms, inconclusive. Batch: EF Core is faster than a Dapper loop (6.3 ms against 16.7 ms for 100 rows; 38 ms against 148 ms for 1,000) and slower than Dapper with a table-valued parameter (4.3 ms and 12.7 ms). |
| Bulk update and delete: parity. | **Mostly confirmed.** | Update of 1,000 rows: 14.5 ms against 13.6 ms, inconclusive. Update of 100 rows: 4.2 ms against 3.2 ms, just past the noise threshold. Delete: invalid in this run; in the indexed rerun 13.8 ms against 13.0 ms for 1,000 rows, inconclusive. |
| Tracking 10,000 rows allocates significant memory; no tracking mitigates it. | **Confirmed.** | Tracked: 18.2 ms and 11.6 MB. No tracking: 7.2 ms and 3.8 MB. Dapper: 5.0 ms and 2.3 MB. |
| Raw SQL through EF Core avoids the translation cost. | **Not confirmed as a performance measure.** | With character-identical SQL, `SqlQueryRaw` is 2.02 times Dapper by ID and 1.68 times on a page, the same as LINQ. The overhead is in the per-call pipeline and context, not in the SQL text. |

Native AOT and cold start are outside the matrix and were not measured.

## Reads

**By ID.** ADO.NET, Dapper and the compiled and pooled EF variant are indistinguishable (153 to 164 μs). The default EF variant allocates 80 KB per call against 7.6 KB; pooling is what removes the allocation (17 KB), and compiling the query is what removes the rest (8.9 KB). Tracking makes no difference for one row (307 μs tracked, 298 μs untracked).

**Pages.** The EF overhead stays at +172 to +190 μs for 20 or 100 rows and for offset 0 or 1,000. The offset costs every variant the same roughly 100 μs, which is server work.

**Volume.** With a projection, the EF ratio falls from 1.74 at 100 rows to 1.41 at 10,000 rows (7.1 ms against 5.1 ms). At that size the gap is per-row work, not the fixed overhead: EF allocates 1.63 times the memory.

**ID lists.** For 10 IDs both EF translations are about 1.8 times Dapper. For 100 IDs the JSON translation is faster than Dapper (553 μs against 666 μs) and the default translation is slower (873 μs). The plan cache is the more important difference:

| Variant | Plans cached for lengths 1 to 100 | Cache size | Row estimate |
|---|---:|---:|---|
| Dapper (one parameter per ID) | 100 | 23.9 MB | accurate |
| EF default (padded parameter lists) | 15 | 2.9 MB | close |
| EF JSON (one `OPENJSON` parameter) | 1 | 48 KB | fixed at 7 rows for any length |

A workload with variable-length ID lists in Dapper fills the plan cache with one plan per length. The JSON form avoids that but gives the optimizer a constant estimate, which is harmless here and can produce a bad plan in a larger query.

## Writes

Write cases run one invocation per iteration with the partition restored before each one, so their noise is 0.3 to 0.5 ms. Differences under about 1 ms are inconclusive.

- **Single insert and single update**: EF is 0.8 to 0.9 ms slower on average in all three repetitions, but that is within twice the noise. Both libraries send the same number of requests.
- **Batch insert**: a Dapper loop sends one request per row (1,000 for 1,000 rows). EF Core groups rows into `MERGE` statements of 42 rows, 24 requests for 1,000 rows. The table-valued parameter sends one. Time follows the number of round trips.
- **Set-based update**: both send one statement with no entities loaded.

## Limits

- **`DeleteSet` in this run is invalid as a library comparison.** `OrderItems.ProductId` references `Products` and had no index, so each deleted product made SQL Server scan the 500,000 order items (confirmed with the estimated plan). Deleting 100 rows took 850 ms in both libraries, and the 1,000-row case was bimodal (about 0.9 s or about 20 s depending on the plan). The index was added afterwards and the family was measured again: see [the indexed rerun](../2026-12-01-deleteset-indexed/report.md). With the index, 100 rows take 3.3 ms in Dapper and 4.3 ms in EF Core, and 1,000 rows take 13.0 ms and 13.8 ms; both differences are inconclusive, which matches the set-based update. The other families of this run were measured without that index; none of them deletes products inside the measured region.
- **Same host, loopback.** A by-ID round trip costs 0.15 ms here. On a real network it costs more, the EF overhead stays the same in absolute terms, and the ratios shrink. The ratios in this report are an upper bound for by-ID reads, not a prediction for a deployed system.
- **Sequential, warm, one client.** Nothing here describes p95 latency, concurrency, connection-pool contention or cold start.
- **CPU governor was `powersave`** on a laptop-class CPU. Some families drifted between repetitions (for example Dapper by name: 159, 154 and 183 μs). The noise column accounts for that drift and several verdicts are inconclusive because of it.
- **One manual command ran during repetition 1** (the manifest script), which briefly disturbed the host.
- **Non-pooled EF variants create a context per operation**, as a scoped registration does per request. An application that runs several queries per request pays the context cost once, not per query.
- **Code at commit `e020081` plus uncommitted files** that were later committed as `f169843` (CI workflow, documentation and the manifest script). No benchmarked code changed between the two.
- **One machine, one run of three repetitions.** The equivalence tests ran before measuring and passed (53 tests).
