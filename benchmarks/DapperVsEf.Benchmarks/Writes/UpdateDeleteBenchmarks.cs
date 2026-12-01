using BenchmarkDotNet.Attributes;
using DapperVsEf.Contracts;
using DapperVsEf.Data;

namespace DapperVsEf.Benchmarks.Writes;

/// <summary>
/// Contract: read one product, raise its price, persist; returns the affected rows.
/// SELECT and UPDATE run without an explicit transaction on both sides.
/// </summary>
[Config(typeof(WriteConfig))]
public class UpdateSingleBenchmarks : WriteBenchmark
{
    private const int Category = WritePartition.UpdateSingleCategory;
    private const int Id = WritePartition.UpdateSingleProductId;
    private const decimal Delta = 1m;

    [IterationSetup]
    public void Reset() => Restore(Category);

    [IterationCleanup]
    public void Validate() =>
        Expect(Observe(Category) == (1, WritePartition.InitialPrice(0) + Delta), "expected the price raised once");

    [GlobalCleanup]
    public void Cleanup() => Restore(Category);

    [Benchmark(Baseline = true)]
    public Task<int> Dapper() => DapperQueries.UpdateProductPriceAsync(ConnectionString, Id, Delta);

    [Benchmark]
    public async Task<int> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.UpdateProductPriceAsync(db, Id, Delta);
    }
}

/// <summary>Contract: raise the price of N qualified rows with one set-based statement in autocommit.</summary>
[Config(typeof(WriteConfig))]
public class UpdateSetBenchmarks : WriteBenchmark
{
    private const decimal Delta = 1m;

    [Params(100, 1_000)]
    public int Rows { get; set; }

    private int Category => WritePartition.UpdateSetCategory(Rows);

    [IterationSetup]
    public void Reset() => Restore(Category);

    [IterationCleanup]
    public void Validate()
    {
        var initialTotal = Enumerable.Range(0, Rows).Sum(WritePartition.InitialPrice);
        Expect(Observe(Category) == (Rows, initialTotal + Rows * Delta), $"expected {Rows} prices raised once");
    }

    [GlobalCleanup]
    public void Cleanup() => Restore(Category);

    [Benchmark(Baseline = true)]
    public Task<int> Dapper() => DapperQueries.UpdatePricesByCategoryAsync(ConnectionString, Category, Delta);

    [Benchmark]
    public async Task<int> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.UpdatePricesByCategoryAsync(db, Category, Delta);
    }
}

/// <summary>Contract: delete N qualified rows with one set-based statement in autocommit.</summary>
[Config(typeof(WriteConfig))]
public class DeleteSetBenchmarks : WriteBenchmark
{
    [Params(100, 1_000)]
    public int Rows { get; set; }

    private int Category => WritePartition.DeleteSetCategory(Rows);

    [IterationSetup]
    public void Reset() => Restore(Category);

    [IterationCleanup]
    public void Validate() => Expect(Observe(Category).Rows == 0, "expected every qualified row deleted");

    [GlobalCleanup]
    public void Cleanup() => Restore(Category);

    [Benchmark(Baseline = true)]
    public Task<int> Dapper() => DapperQueries.DeleteProductsByCategoryAsync(ConnectionString, Category);

    [Benchmark]
    public async Task<int> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.DeleteProductsByCategoryAsync(db, Category);
    }
}
