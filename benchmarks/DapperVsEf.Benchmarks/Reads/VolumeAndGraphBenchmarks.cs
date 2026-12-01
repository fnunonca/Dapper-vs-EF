using BenchmarkDotNet.Attributes;
using DapperVsEf.Contracts;
using DapperVsEf.Data;

namespace DapperVsEf.Benchmarks.Reads;

/// <summary>Contract: the first N products as a fully materialized ProductDto list.</summary>
[Config(typeof(ReadConfig))]
public class VolumeDtoBenchmarks : DbBenchmark
{
    [Params(100, 1_000, 10_000)]
    public int Rows { get; set; }

    [Benchmark(Baseline = true)]
    public Task<List<ProductDto>> Dapper() => DapperQueries.GetProductDtosUpToIdAsync(ConnectionString, Rows);

    [Benchmark]
    public async Task<List<ProductDto>> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductDtosUpToIdAsync(db, Rows);
    }
}

/// <summary>
/// Contract: the first N products as fully materialized Product entities, same model.
/// Shows how the cost of change tracking grows with the number of rows.
/// </summary>
[Config(typeof(ReadConfig))]
public class VolumeEntityBenchmarks : DbBenchmark
{
    [Params(1_000, 10_000)]
    public int Rows { get; set; }

    [Benchmark(Baseline = true)]
    public Task<List<Product>> Dapper() => DapperQueries.GetProductsUpToIdAsync(ConnectionString, Rows);

    [Benchmark]
    public async Task<List<Product>> EfTracking()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductsUpToIdTrackingAsync(db, Rows);
    }

    [Benchmark]
    public async Task<List<Product>> EfNoTracking()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductsUpToIdNoTrackingAsync(db, Rows);
    }
}

/// <summary>
/// Contract: the first N orders as OrderDto with their items, no duplicates, stable order.
/// The cost of assembling the DTO graph is part of the measurement. EfSplit sends one
/// query per collection, so it makes more round trips than the other two.
/// </summary>
[Config(typeof(ReadConfig))]
public class OrderWithItemsBenchmarks : DbBenchmark
{
    [Params(1, 100)]
    public int Orders { get; set; }

    [Benchmark(Baseline = true)]
    public Task<List<OrderDto>> Dapper() => DapperQueries.GetOrdersWithItemsAsync(ConnectionString, Orders);

    [Benchmark]
    public async Task<List<OrderDto>> EfInclude()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetOrdersWithItemsAsync(db, Orders);
    }

    [Benchmark]
    public async Task<List<OrderDto>> EfSplit()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetOrdersWithItemsSplitAsync(db, Orders);
    }
}
