using BenchmarkDotNet.Attributes;
using DapperVsEf.Contracts;
using DapperVsEf.Data;

namespace DapperVsEf.Benchmarks.Writes;

/// <summary>
/// Contract: insert one product and return its generated ID. One statement in autocommit
/// on both sides; no explicit transaction.
/// </summary>
[Config(typeof(WriteConfig))]
public class InsertSingleBenchmarks : WriteBenchmark
{
    private const int Category = WritePartition.InsertSingleCategory;
    private static readonly NewProduct Input = new("Inserted product", Category, 12.34m, 5);

    [IterationSetup]
    public void Reset() => Restore(Category);

    [IterationCleanup]
    public void Validate() => Expect(Observe(Category) == (1, Input.Price), "expected exactly one inserted row");

    [GlobalCleanup]
    public void Cleanup() => Restore(Category);

    [Benchmark(Baseline = true)]
    public Task<int> Dapper() => DapperQueries.InsertProductAsync(ConnectionString, Input);

    [Benchmark]
    public async Task<int> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.InsertProductAsync(db, Input);
    }
}

/// <summary>
/// Contract: insert N products atomically and return the inserted count. The three variants
/// are complete sending strategies, not the same work: DapperLoop runs N sequential
/// statements, DapperTvp sends one statement, EfSaveChanges uses the provider's batching.
/// Building the TVP payload, the Dapper parameters and the EF entities is measured; the
/// shared input list is prepared outside.
/// </summary>
[Config(typeof(WriteConfig))]
public class InsertBatchBenchmarks : WriteBenchmark
{
    private const int Category = WritePartition.InsertBatchCategory;

    [Params(100, 1_000)]
    public int Rows { get; set; }

    private List<NewProduct> _input = [];

    public static List<NewProduct> BuildInput(int rows) =>
        [.. Enumerable.Range(0, rows).Select(i => new NewProduct($"Batch product {i:D4}", Category, 10.5m + i % 100, i % 50))];

    protected override void Setup() => _input = BuildInput(Rows);

    [IterationSetup]
    public void Reset() => Restore(Category);

    [IterationCleanup]
    public void Validate() => Expect(Observe(Category).Rows == Rows, $"expected {Rows} inserted rows");

    [GlobalCleanup]
    public void Cleanup() => Restore(Category);

    [Benchmark(Baseline = true)]
    public Task<int> DapperLoop() => DapperQueries.InsertProductsLoopAsync(ConnectionString, _input);

    [Benchmark]
    public Task<int> DapperTvp() => DapperQueries.InsertProductsTvpAsync(ConnectionString, _input);

    [Benchmark]
    public async Task<int> EfSaveChanges()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.InsertProductsAsync(db, _input);
    }
}
