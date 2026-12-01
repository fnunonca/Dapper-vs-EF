using BenchmarkDotNet.Attributes;
using DapperVsEf.Contracts;
using DapperVsEf.Data;

namespace DapperVsEf.Benchmarks.Reads;

/// <summary>
/// Contract: one full Product entity or null. Same model and columns in every variant;
/// isolates the cost of change tracking on a single row.
/// </summary>
[Config(typeof(ReadConfig))]
public class ProductByIdEntityBenchmarks : DbBenchmark
{
    [Params(true, false)]
    public bool Exists { get; set; }

    private int Id => Exists ? ExistingProductId : MissingProductId;

    [Benchmark(Baseline = true)]
    public Task<Product?> Dapper() => DapperQueries.GetProductByIdAsync(ConnectionString, Id);

    [Benchmark]
    public async Task<Product?> EfTracking()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductByIdTrackingAsync(db, Id);
    }

    [Benchmark]
    public async Task<Product?> EfNoTracking()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductByIdNoTrackingAsync(db, Id);
    }
}

/// <summary>
/// Contract: ProductDto list for an exact name, ordered by ID. The text parameter is
/// nvarchar(100) on both sides (DbString in Dapper, column mapping in EF).
/// </summary>
[Config(typeof(ReadConfig))]
public class ProductsByNameBenchmarks : DbBenchmark
{
    [Params(true, false)]
    public bool Exists { get; set; }

    private string _name = "";

    protected override void Setup() =>
        _name = Exists ? SeedData.ProductName(ExistingProductId) : "Missing product";

    [Benchmark(Baseline = true)]
    public Task<List<ProductDto>> Dapper() => DapperQueries.GetProductsByNameAsync(ConnectionString, _name);

    [Benchmark]
    public async Task<List<ProductDto>> Ef()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductsByNameAsync(db, _name);
    }
}

/// <summary>
/// Contract: ProductDto list for a set of distinct existing IDs, ordered by ID.
/// The list is sparse and deterministic and is prepared outside the measured method.
/// </summary>
[Config(typeof(ReadConfig))]
public class ProductsByIdsBenchmarks : DbBenchmark
{
    [Params(10, 100)]
    public int Count { get; set; }

    private int[] _ids = [];

    /// <summary>Every 9th product: the 100-ID list still fits the Smoke profile.</summary>
    public static int[] SparseIds(int count) => [.. Enumerable.Range(0, count).Select(i => 1 + i * 9)];

    protected override void Setup() => _ids = SparseIds(Count);

    [Benchmark(Baseline = true)]
    public Task<List<ProductDto>> Dapper() => DapperQueries.GetProductsByIdsAsync(ConnectionString, _ids);

    [Benchmark]
    public async Task<List<ProductDto>> EfDefault()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductsByIdsAsync(db, _ids);
    }

    [Benchmark]
    public async Task<List<ProductDto>> EfJson()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductsByIdsJsonAsync(db, _ids);
    }
}

/// <summary>Contract: by-ID ProductDto with the exact SQL text and parameter on both sides.</summary>
[Config(typeof(ReadConfig))]
public class IdenticalSqlByIdBenchmarks : DbBenchmark
{
    [Benchmark(Baseline = true)]
    public Task<ProductDto?> Dapper() => DapperQueries.GetProductDtoByIdAsync(ConnectionString, ExistingProductId);

    [Benchmark]
    public async Task<ProductDto?> EfSqlQuery()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductDtoByIdSqlAsync(db, ExistingProductId);
    }
}

/// <summary>Contract: one 100-row page with the exact SQL text and parameters on both sides.</summary>
[Config(typeof(ReadConfig))]
public class IdenticalSqlPageBenchmarks : DbBenchmark
{
    private const int PageSize = 100;

    [Benchmark(Baseline = true)]
    public Task<List<ProductDto>> Dapper() => DapperQueries.GetProductPageAsync(ConnectionString, PageCategoryId, 0, PageSize);

    [Benchmark]
    public async Task<List<ProductDto>> EfSqlQuery()
    {
        await using var db = new BenchDbContext(Options);
        return await EfQueries.GetProductPageSqlAsync(db, PageCategoryId, 0, PageSize);
    }
}
