using BenchmarkDotNet.Attributes;
using DapperVsEf.Contracts;
using DapperVsEf.Data;

namespace DapperVsEf.Benchmarks.Reads;

/// <summary>
/// Contract: one ProductDto or null for a product ID. Same five columns in every variant.
/// The EF variants add one optimization at a time: plain, compiled query, pooled context, both.
/// </summary>
[Config(typeof(ReadConfig))]
public class ProductByIdDtoBenchmarks : DbBenchmark
{
    [Params(true, false)]
    public bool Exists { get; set; }

    private int Id => Exists ? ExistingProductId : MissingProductId;

    [Benchmark]
    public Task<ProductDto?> AdoNet() => AdoNetQueries.GetProductDtoByIdAsync(ConnectionString, Id);

    [Benchmark(Baseline = true)]
    public Task<ProductDto?> Dapper() => DapperQueries.GetProductDtoByIdAsync(ConnectionString, Id);

    [Benchmark]
    public async Task<ProductDto?> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductDtoByIdAsync(db, Id);
    }

    [Benchmark]
    public async Task<ProductDto?> EfCompiled()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductDtoByIdCompiledAsync(db, Id);
    }

    [Benchmark]
    public async Task<ProductDto?> EfPooled()
    {
        await using var db = Pool.CreateDbContext();
        return await EfQueries.GetProductDtoByIdAsync(db, Id);
    }

    [Benchmark]
    public async Task<ProductDto?> EfCompiledPooled()
    {
        await using var db = Pool.CreateDbContext();
        return await EfQueries.GetProductDtoByIdCompiledAsync(db, Id);
    }
}
