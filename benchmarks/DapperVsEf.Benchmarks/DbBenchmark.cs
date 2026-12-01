using BenchmarkDotNet.Attributes;
using DapperVsEf.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace DapperVsEf.Benchmarks;

/// <summary>
/// Measurement boundary for every benchmark: create or acquire and dispose the context or
/// connection, open it from the pool, run the SQL and materialize the result. Options and
/// factories are prepared here, outside the measured method.
/// </summary>
public abstract class DbBenchmark
{
    /// <summary>Exists in every seed profile, including Smoke (1,000 products).</summary>
    protected const int ExistingProductId = 421;
    protected const int MissingProductId = -1;
    protected const int PageCategoryId = 3;

    protected string ConnectionString { get; private set; } = null!;
    protected DbContextOptions<BenchDbContext> Options { get; private set; } = null!;
    protected PooledDbContextFactory<BenchDbContext> Pool { get; private set; } = null!;

    [GlobalSetup]
    public void BaseSetup()
    {
        ConnectionString = Environment.GetEnvironmentVariable("BENCHMARK_CONNECTION_STRING")
            ?? throw new InvalidOperationException("BENCHMARK_CONNECTION_STRING is not set. Use scripts/benchmark.sh.");
        Options = BenchDbContext.CreateOptions(ConnectionString);
        Pool = new PooledDbContextFactory<BenchDbContext>(Options);
        Setup();
    }

    protected virtual void Setup()
    {
    }
}
