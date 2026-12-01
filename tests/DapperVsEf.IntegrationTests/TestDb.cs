using DapperVsEf.Contracts;
using DapperVsEf.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

// Tests share one database and some of them mutate it, so they never run in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace DapperVsEf.IntegrationTests;

/// <summary>
/// The tests database, prepared beforehand with the Smoke profile:
/// dotnet run --project tools/DapperVsEf.Database -- prepare --target tests --profile smoke
/// </summary>
internal static class TestDb
{
    public static readonly SeedProfile Profile = SeedProfile.Smoke;

    public static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("TEST_CONNECTION_STRING")
        ?? throw new InvalidOperationException("TEST_CONNECTION_STRING is not set. Source scripts/env.sh first.");

    public static readonly DbContextOptions<BenchDbContext> Options = BenchDbContext.CreateOptions(ConnectionString);

    public static BenchDbContext Context() => new(Options);
}
