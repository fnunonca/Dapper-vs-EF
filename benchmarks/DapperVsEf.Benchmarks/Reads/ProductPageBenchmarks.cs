using BenchmarkDotNet.Attributes;
using DapperVsEf.Contracts;
using DapperVsEf.Data;

namespace DapperVsEf.Benchmarks.Reads;

/// <summary>
/// Contract: one page of ProductDto for a category, ordered by ID, fully materialized.
/// The EF variants add one optimization at a time: plain, compiled query, pooled context, both.
/// </summary>
[Config(typeof(ReadConfig))]
public class ProductPageBenchmarks : DbBenchmark
{
    [Params(20, 100)]
    public int PageSize { get; set; }

    [Params(0, 1000)]
    public int Offset { get; set; }

    [Benchmark]
    public Task<List<ProductDto>> AdoNet() =>
        AdoNetQueries.GetProductPageAsync(ConnectionString, PageCategoryId, Offset, PageSize);

    [Benchmark(Baseline = true)]
    public Task<List<ProductDto>> Dapper() =>
        DapperQueries.GetProductPageAsync(ConnectionString, PageCategoryId, Offset, PageSize);

    [Benchmark]
    public async Task<List<ProductDto>> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductPageAsync(db, PageCategoryId, Offset, PageSize);
    }

    [Benchmark]
    public async Task<List<ProductDto>> EfCompiled()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductPageCompiledAsync(db, PageCategoryId, Offset, PageSize);
    }

    [Benchmark]
    public async Task<List<ProductDto>> EfPooled()
    {
        await using var db = Pool.CreateDbContext();
        return await EfQueries.GetProductPageAsync(db, PageCategoryId, Offset, PageSize);
    }

    [Benchmark]
    public async Task<List<ProductDto>> EfCompiledPooled()
    {
        await using var db = Pool.CreateDbContext();
        return await EfQueries.GetProductPageCompiledAsync(db, PageCategoryId, Offset, PageSize);
    }
}
