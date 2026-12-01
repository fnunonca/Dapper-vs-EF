# Benchmark report: 2026-12-01-standard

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
| **Dapper** | 865.21 | 843.14 | 839.48 | 849.28 | 24.11 | 1.00 | n/a | 4.86 KB | 1.00 | 0.00 |
| Ef | 866.89 | 866.17 | 859.61 | 864.22 | 23.22 | 1.02 | +14.95 (inconclusive) | 129.73 KB | 26.70 | 0.00 |

**Rows=1000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (s) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 8.97 | 9.11 | 9.04 | 9.04 | 8.95 | 1.00 | n/a | 4.86 KB | 1.00 | 0.00 |
| Ef | 8.92 | 9.16 | 9.49 | 9.19 | 9.20 | 1.02 | +0.15 (inconclusive) | 129.46 KB | 26.64 | 0.00 |

## IdenticalSqlById

**no parameters** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 152.43 | 152.20 | 154.82 | 153.15 | 6.36 | 1.00 | n/a | 7.56 KB | 1.00 | 0.73 |
| EfSqlQuery | 305.37 | 304.27 | 320.71 | 310.12 | 13.51 | 2.02 | +156.97 (slower) | 80.10 KB | 10.60 | 9.77 |

## IdenticalSqlPage

**no parameters** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 230.42 | 228.63 | 241.37 | 233.47 | 8.06 | 1.00 | n/a | 31.17 KB | 1.00 | 3.50 |
| EfSqlQuery | 386.37 | 383.81 | 408.72 | 392.97 | 14.89 | 1.68 | +159.50 (slower) | 113.60 KB | 3.64 | 13.67 |

## InsertBatch

**Rows=100** (baseline: DapperLoop)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **DapperLoop** | 16.31 | 17.17 | 16.57 | 16.68 | 1.27 | 1.00 | n/a | 423.03 KB | 1.00 | 0.00 |
| DapperTvp | 4.17 | 4.39 | 4.19 | 4.25 | 0.46 | 0.25 | -12.43 (faster) | 58.36 KB | 0.14 | 0.00 |
| EfSaveChanges | 6.22 | 6.38 | 6.26 | 6.29 | 0.65 | 0.38 | -10.39 (faster) | 1000.17 KB | 2.36 | 0.00 |

Direct comparison EfSaveChanges / DapperTvp: ratio 1.48, difference +2.04 ms (slower).

**Rows=1000** (baseline: DapperLoop)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **DapperLoop** | 138.44 | 154.15 | 149.95 | 147.51 | 8.44 | 1.00 | n/a | 4.07 MB | 1.00 | 0.00 |
| DapperTvp | 11.80 | 13.38 | 12.80 | 12.66 | 1.18 | 0.09 | -134.85 (faster) | 480.09 KB | 0.12 | 0.00 |
| EfSaveChanges | 34.74 | 38.84 | 40.96 | 38.18 | 3.16 | 0.26 | -109.33 (faster) | 8.63 MB | 2.12 | 1000.00 |

Direct comparison EfSaveChanges / DapperTvp: ratio 3.02, difference +25.52 ms (slower).

## InsertSingle

**no parameters** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 1.82 | 1.84 | 1.89 | 1.85 | 0.27 | 1.00 | n/a | 8.47 KB | 1.00 | 0.00 |
| Ef | 2.59 | 2.68 | 2.66 | 2.65 | 0.45 | 1.43 | +0.80 (inconclusive) | 138.23 KB | 16.32 | 0.00 |

## OrderWithItems

**Orders=1** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 173.39 | 170.89 | 185.91 | 176.73 | 8.05 | 1.00 | n/a | 10.85 KB | 1.00 | 1.06 |
| EfInclude | 352.87 | 345.15 | 364.09 | 354.04 | 13.35 | 2.00 | +177.31 (slower) | 86.84 KB | 8.00 | 9.77 |
| EfSplit | 530.30 | 518.78 | 533.62 | 527.57 | 20.47 | 2.99 | +350.84 (slower) | 98.68 KB | 9.10 | 11.72 |

**Orders=100** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 0.59 | 0.59 | 0.61 | 0.59 | 0.02 | 1.00 | n/a | 208.79 KB | 1.00 | 25.39 |
| EfInclude | 1.36 | 1.43 | 1.48 | 1.42 | 0.06 | 2.40 | +0.83 (slower) | 469.26 KB | 2.25 | 55.99 |
| EfSplit | 1.28 | 1.23 | 1.28 | 1.26 | 0.04 | 2.13 | +0.67 (slower) | 420.57 KB | 2.01 | 50.78 |

## ProductByIdDto

**Exists=False** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops | Over AdoNet |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| AdoNet | 155.96 | 154.96 | 146.73 | 152.55 | 5.98 | 1.01 | +1.75 (inconclusive) | 6.13 KB | 0.84 | 0.73 | floor |
| **Dapper** | 148.28 | 153.83 | 150.28 | 150.80 | 7.08 | 1.00 | n/a | 7.26 KB | 1.00 | 0.73 | -1.75 (inconclusive) |
| Ef | 305.84 | 343.03 | 316.20 | 321.69 | 19.47 | 2.13 | +170.89 (slower) | 80.04 KB | 11.03 | 9.77 | +169.14 |
| EfCompiled | 258.59 | 301.53 | 273.65 | 277.92 | 21.79 | 1.84 | +127.12 (slower) | 70.51 KB | 9.72 | 7.98 | +125.37 |
| EfPooled | 195.91 | 226.19 | 197.63 | 206.58 | 17.00 | 1.37 | +55.78 (slower) | 16.92 KB | 2.33 | 1.95 | +54.03 |
| EfCompiledPooled | 155.57 | 173.70 | 146.95 | 158.74 | 13.65 | 1.05 | +7.95 (inconclusive) | 8.54 KB | 1.18 | 0.98 | +6.19 (inconclusive) |

**Exists=True** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops | Over AdoNet |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| AdoNet | 154.29 | 160.92 | 144.68 | 153.30 | 8.17 | 0.98 | -3.56 (inconclusive) | 6.33 KB | 0.84 | 0.73 | floor |
| **Dapper** | 152.54 | 170.74 | 147.27 | 156.85 | 12.32 | 1.00 | n/a | 7.55 KB | 1.00 | 0.65 | +3.56 (inconclusive) |
| Ef | 318.63 | 336.98 | 286.83 | 314.15 | 25.37 | 2.00 | +157.30 (slower) | 80.21 KB | 10.62 | 9.77 | +160.85 |
| EfCompiled | 276.27 | 293.68 | 248.81 | 272.92 | 22.62 | 1.74 | +116.07 (slower) | 70.88 KB | 9.38 | 8.14 | +119.63 |
| EfPooled | 207.18 | 225.33 | 190.25 | 207.59 | 17.54 | 1.32 | +50.74 (slower) | 17.14 KB | 2.27 | 1.95 | +54.29 |
| EfCompiledPooled | 165.05 | 173.82 | 152.40 | 163.76 | 10.76 | 1.04 | +6.91 (inconclusive) | 8.92 KB | 1.18 | 0.98 | +10.46 (inconclusive) |

## ProductByIdEntity

**Exists=False** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 148.83 | 147.03 | 141.11 | 145.66 | 4.04 | 1.00 | n/a | 7.24 KB | 1.00 | 0.73 |
| EfTracking | 315.12 | 302.03 | 273.22 | 296.79 | 21.43 | 2.04 | +151.13 (slower) | 75.75 KB | 10.47 | 8.79 |
| EfNoTracking | 304.95 | 291.67 | 283.15 | 293.26 | 15.70 | 2.01 | +147.60 (slower) | 76.84 KB | 10.62 | 8.79 |

**Exists=True** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 151.64 | 147.43 | 142.45 | 147.17 | 4.60 | 1.00 | n/a | 7.56 KB | 1.00 | 0.73 |
| EfTracking | 318.98 | 314.05 | 287.01 | 306.68 | 17.21 | 2.08 | +159.51 (slower) | 77.40 KB | 10.24 | 8.79 |
| EfNoTracking | 308.17 | 312.10 | 273.56 | 297.94 | 21.21 | 2.02 | +150.77 (slower) | 77.22 KB | 10.21 | 8.79 |

## ProductPage

**PageSize=20&Offset=0** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops | Over AdoNet |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| AdoNet | 175.70 | 180.40 | 171.69 | 175.93 | 7.92 | 0.97 | -4.96 (inconclusive) | 9.48 KB | 0.74 | 0.98 | floor |
| **Dapper** | 178.28 | 183.21 | 181.19 | 180.90 | 8.46 | 1.00 | n/a | 12.75 KB | 1.00 | 1.46 | +4.96 (inconclusive) |
| Ef | 370.84 | 379.52 | 361.05 | 370.47 | 15.46 | 2.05 | +189.57 (slower) | 97.74 KB | 7.66 | 11.72 | +194.54 |
| EfCompiled | 321.11 | 318.56 | 323.95 | 321.21 | 12.91 | 1.78 | +140.31 (slower) | 84.26 KB | 6.61 | 9.77 | +145.28 |
| EfPooled | 264.09 | 264.44 | 262.90 | 263.81 | 12.22 | 1.46 | +82.91 (slower) | 34.35 KB | 2.69 | 3.91 | +87.88 |
| EfCompiledPooled | 210.91 | 210.51 | 208.83 | 210.08 | 8.22 | 1.16 | +29.19 (slower) | 22.22 KB | 1.74 | 2.52 | +34.15 |

**PageSize=20&Offset=1000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops | Over AdoNet |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| AdoNet | 273.52 | 267.70 | 289.33 | 276.85 | 11.19 | 1.00 | -1.13 (inconclusive) | 9.48 KB | 0.74 | 0.98 | floor |
| **Dapper** | 258.49 | 285.35 | 290.09 | 277.97 | 17.04 | 1.00 | n/a | 12.76 KB | 1.00 | 1.46 | +1.13 (inconclusive) |
| Ef | 415.13 | 467.18 | 468.01 | 450.11 | 30.30 | 1.62 | +172.13 (slower) | 97.40 KB | 7.64 | 11.72 | +173.26 |
| EfCompiled | 383.80 | 419.36 | 428.14 | 410.43 | 23.48 | 1.48 | +132.46 (slower) | 84.27 KB | 6.61 | 9.77 | +133.58 |
| EfPooled | 372.11 | 352.11 | 369.70 | 364.64 | 13.21 | 1.31 | +86.66 (slower) | 34.32 KB | 2.69 | 3.91 | +87.79 |
| EfCompiledPooled | 304.51 | 299.52 | 305.11 | 303.05 | 10.29 | 1.09 | +25.07 (inconclusive) | 22.28 KB | 1.75 | 2.44 | +26.20 |

**PageSize=100&Offset=0** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops | Over AdoNet |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| AdoNet | 225.17 | 229.51 | 220.34 | 225.01 | 8.71 | 0.94 | -13.34 (inconclusive) | 18.86 KB | 0.60 | 1.95 | floor |
| **Dapper** | 237.98 | 240.75 | 236.30 | 238.34 | 8.50 | 1.00 | n/a | 31.18 KB | 1.00 | 3.42 | +13.34 (inconclusive) |
| Ef | 408.52 | 439.92 | 424.75 | 424.40 | 15.70 | 1.78 | +186.06 (slower) | 122.96 KB | 3.94 | 13.67 | +199.39 |
| EfCompiled | 374.06 | 379.73 | 390.50 | 381.43 | 14.17 | 1.60 | +143.09 (slower) | 108.64 KB | 3.48 | 12.70 | +156.42 |
| EfPooled | 313.50 | 321.97 | 326.67 | 320.71 | 12.58 | 1.35 | +82.37 (slower) | 59.77 KB | 1.92 | 6.84 | +95.70 |
| EfCompiledPooled | 261.63 | 267.99 | 266.19 | 265.27 | 9.60 | 1.11 | +26.93 (slower) | 46.61 KB | 1.50 | 5.37 | +40.26 |

**PageSize=100&Offset=1000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops | Over AdoNet |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| AdoNet | 319.03 | 336.66 | 330.21 | 328.63 | 8.92 | 0.96 | -12.26 (inconclusive) | 18.86 KB | 0.61 | 1.95 | floor |
| **Dapper** | 334.76 | 348.65 | 339.27 | 340.89 | 12.55 | 1.00 | n/a | 31.16 KB | 1.00 | 3.42 | +12.26 (inconclusive) |
| Ef | 507.97 | 515.75 | 534.79 | 519.50 | 19.28 | 1.52 | +178.61 (slower) | 122.78 KB | 3.94 | 13.67 | +190.87 |
| EfCompiled | 465.12 | 468.42 | 467.14 | 466.90 | 17.72 | 1.37 | +126.00 (slower) | 108.59 KB | 3.48 | 12.37 | +138.26 |
| EfPooled | 416.58 | 409.64 | 407.83 | 411.35 | 14.67 | 1.21 | +70.45 (slower) | 59.67 KB | 1.91 | 6.84 | +82.72 |
| EfCompiledPooled | 347.14 | 361.48 | 353.83 | 354.15 | 12.33 | 1.04 | +13.25 (inconclusive) | 46.62 KB | 1.50 | 5.37 | +25.52 |

## ProductsByIds

**Count=10** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 215.97 | 231.64 | 246.58 | 231.40 | 15.31 | 1.00 | n/a | 13.71 KB | 1.00 | 1.46 |
| EfDefault | 414.10 | 432.45 | 454.00 | 433.52 | 19.97 | 1.87 | +202.12 (slower) | 103.54 KB | 7.55 | 12.04 |
| EfJson | 378.56 | 398.15 | 437.06 | 404.59 | 29.78 | 1.75 | +173.19 (slower) | 87.48 KB | 6.38 | 10.74 |

**Count=100** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 644.28 | 687.79 | 665.09 | 665.72 | 21.76 | 1.00 | n/a | 64.45 KB | 1.00 | 7.81 |
| EfDefault | 860.31 | 913.57 | 844.70 | 872.86 | 36.11 | 1.31 | +207.14 (slower) | 243.87 KB | 3.78 | 29.30 |
| EfJson | 543.55 | 573.29 | 541.31 | 552.71 | 17.85 | 0.83 | -113.01 (faster) | 121.59 KB | 1.89 | 14.32 |

## ProductsByName

**Exists=False** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 157.93 | 169.77 | 171.23 | 166.31 | 10.47 | 1.00 | n/a | 7.42 KB | 1.00 | 0.65 |
| Ef | 332.55 | 321.47 | 332.07 | 328.70 | 8.86 | 1.98 | +162.39 (slower) | 81.14 KB | 10.94 | 9.77 |

**Exists=True** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 158.63 | 154.14 | 183.26 | 165.34 | 15.68 | 1.00 | n/a | 7.69 KB | 1.00 | 0.65 |
| Ef | 311.57 | 342.34 | 360.79 | 338.23 | 24.86 | 2.05 | +172.89 (slower) | 81.54 KB | 10.61 | 9.77 |

## UpdateSet

**Rows=100** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 3.23 | 3.30 | 3.13 | 3.22 | 0.46 | 1.00 | n/a | 6.24 KB | 1.00 | 0.00 |
| Ef | 4.20 | 4.18 | 4.23 | 4.21 | 0.47 | 1.31 | +0.99 (slower) | 133.16 KB | 21.33 | 0.00 |

**Rows=1000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 13.65 | 13.65 | 13.39 | 13.56 | 1.23 | 1.00 | n/a | 6.24 KB | 1.00 | 0.00 |
| Ef | 14.29 | 14.68 | 14.38 | 14.45 | 1.26 | 1.07 | +0.89 (inconclusive) | 133.16 KB | 21.33 | 0.00 |

## UpdateSingle

**no parameters** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 2.14 | 2.28 | 2.08 | 2.17 | 0.32 | 1.00 | n/a | 12.52 KB | 1.00 | 0.00 |
| Ef | 3.00 | 3.12 | 3.04 | 3.05 | 0.46 | 1.41 | +0.88 (inconclusive) | 148.25 KB | 11.85 | 0.00 |

## VolumeDto

**Rows=100** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 223.84 | 219.42 | 226.32 | 223.19 | 8.75 | 1.00 | n/a | 30.64 KB | 1.00 | 3.42 |
| Ef | 386.46 | 389.78 | 386.56 | 387.60 | 16.79 | 1.74 | +164.41 (slower) | 112.91 KB | 3.68 | 13.67 |

**Rows=1000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (μs) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 532.49 | 555.66 | 559.98 | 549.38 | 21.01 | 1.00 | n/a | 234.60 KB | 1.00 | 28.32 |
| Ef | 831.99 | 876.66 | 823.89 | 844.18 | 33.33 | 1.54 | +294.80 (slower) | 451.33 KB | 1.92 | 54.69 |

**Rows=10000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 4.89 | 5.14 | 5.11 | 5.05 | 0.20 | 1.00 | n/a | 2.34 MB | 1.00 | 296.88 |
| Ef | 7.16 | 7.10 | 7.16 | 7.14 | 0.30 | 1.41 | +2.09 (slower) | 3.82 MB | 1.63 | 520.83 |

## VolumeEntity

**Rows=1000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 0.53 | 0.53 | 0.54 | 0.54 | 0.02 | 1.00 | n/a | 234.59 KB | 1.00 | 28.32 |
| EfTracking | 1.47 | 1.49 | 1.49 | 1.48 | 0.07 | 2.77 | +0.95 (slower) | 1.23 MB | 5.36 | 148.44 |
| EfNoTracking | 0.84 | 0.85 | 0.84 | 0.84 | 0.04 | 1.58 | +0.31 (slower) | 449.38 KB | 1.92 | 54.69 |

**Rows=10000** (baseline: Dapper)

| Variant | Run 1 | Run 2 | Run 3 | Mean (ms) | Noise | Ratio | vs. baseline | Allocated | Alloc ratio | Gen0 / 1k ops |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| **Dapper** | 4.90 | 5.05 | 5.03 | 4.99 | 0.18 | 1.00 | n/a | 2.34 MB | 1.00 | 296.88 |
| EfTracking | 18.60 | 18.03 | 18.10 | 18.24 | 0.63 | 3.65 | +13.25 (slower) | 11.56 MB | 4.93 | 1614.58 |
| EfNoTracking | 6.99 | 7.03 | 7.60 | 7.21 | 0.34 | 1.44 | +2.21 (slower) | 3.82 MB | 1.63 | 526.04 |

## Execution time

Total benchmark time: 297 min 11 s over 42 family executions.

| Repetition | Family order |
|---:|---|
| 1 | ProductByIdDto (474 s), ProductByIdEntity (126 s), ProductsByName (157 s), ProductsByIds (194 s), ProductPage (1002 s), VolumeDto (205 s), VolumeEntity (259 s), IdenticalSql (191 s), OrderWithItems (218 s), InsertSingle (194 s), InsertBatch (553 s), UpdateSingle (191 s), UpdateSet (410 s), DeleteSet (2079 s) |
| 2 | ProductByIdEntity (168 s), ProductsByName (158 s), ProductsByIds (147 s), ProductPage (676 s), VolumeDto (251 s), VolumeEntity (272 s), IdenticalSql (147 s), OrderWithItems (228 s), InsertSingle (197 s), InsertBatch (575 s), UpdateSingle (201 s), UpdateSet (413 s), DeleteSet (2024 s), ProductByIdDto (426 s) |
| 3 | ProductsByName (126 s), ProductsByIds (230 s), ProductPage (617 s), VolumeDto (139 s), VolumeEntity (142 s), IdenticalSql (91 s), OrderWithItems (133 s), InsertSingle (205 s), InsertBatch (596 s), UpdateSingle (195 s), UpdateSet (397 s), DeleteSet (2140 s), ProductByIdDto (504 s), ProductByIdEntity (180 s) |
