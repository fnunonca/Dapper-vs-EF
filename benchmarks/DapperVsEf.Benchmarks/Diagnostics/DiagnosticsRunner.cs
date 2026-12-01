using System.Data;
using System.Globalization;
using System.Text;
using System.Xml.Linq;
using DapperVsEf.Benchmarks.Reads;
using DapperVsEf.Benchmarks.Writes;
using DapperVsEf.Contracts;
using DapperVsEf.Data;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Benchmarks.Diagnostics;

/// <summary>
/// Diagnostic pass, separate from the timed benchmarks: runs every variant once under a
/// tagged connection and reports the requests SQL Server received. Differences in SQL,
/// plans or round trips explain total cost, not only ORM overhead.
/// </summary>
internal static class DiagnosticsRunner
{
    private const int MaxSqlLength = 700;

    private sealed record Scenario(string Family, string Variant, Func<string, Task> Run, int? RestoreCategory = null);

    public static async Task<int> RunAsync(string[] args)
    {
        var output = args.Length == 2 && args[0] == "--out" ? args[1] : throw new ArgumentException("Usage: diagnose --out <directory>");
        var connectionString = Environment.GetEnvironmentVariable("BENCHMARK_CONNECTION_STRING")
            ?? throw new InvalidOperationException("BENCHMARK_CONNECTION_STRING is not set. Use scripts/benchmark.sh.");

        var report = new StringBuilder();
        report.AppendLine("# Diagnostic pass: SQL, parameters, transactions and round trips");
        report.AppendLine();
        report.AppendLine("Captured server-side with Extended Events (`rpc_completed`, `sql_batch_completed`, `sql_transaction`), one execution per variant after a warm-up execution. Not timed.");
        report.AppendLine();
        report.AppendLine($"- Dapper list expansion padding (`SqlMapper.Settings.PadListExpansions`): `{Dapper.SqlMapper.Settings.PadListExpansions}`");
        report.AppendLine("- EF Core batch size (`MinBatchSize`/`MaxBatchSize`): provider defaults, not configured");
        report.AppendLine("- Requests = RPC and batch requests received. Explicit transaction requests (begin, commit) are additional round trips and are listed separately.");
        report.AppendLine();

        await StatementsAsync(connectionString, report);
        await PlanCacheAsync(connectionString, report);

        Directory.CreateDirectory(output);
        var path = Path.Combine(output, "diagnostics.md");
        await File.WriteAllTextAsync(path, report.ToString());
        Console.WriteLine($"diagnostics written to {path}");
        return 0;
    }

    private static async Task StatementsAsync(string connectionString, StringBuilder report)
    {
        var capture = new EventCapture(connectionString);
        var scenarios = Scenarios();

        // Warm-up under an untagged connection, so one-time work is not attributed to a variant.
        foreach (var scenario in scenarios)
        {
            await RestoreAsync(connectionString, scenario.RestoreCategory);
            await scenario.Run(connectionString);
        }

        await capture.StartAsync(withPlans: false);
        foreach (var scenario in scenarios)
        {
            await RestoreAsync(connectionString, scenario.RestoreCategory);
            await scenario.Run(capture.Tagged($"{scenario.Family}/{scenario.Variant}"));
        }

        var events = await capture.StopAndReadAsync();
        await RestoreAsync(connectionString, 0, all: true);

        report.AppendLine("## Statements per variant");
        foreach (var family in scenarios.GroupBy(s => s.Family))
        {
            report.AppendLine();
            report.AppendLine($"### {family.Key}");
            foreach (var scenario in family)
            {
                var own = events.Where(e => e.Tag == $"{scenario.Family}/{scenario.Variant}").ToList();
                var requests = own.Where(IsRequest).ToList();
                var userTransactions = own.Where(e => e.Name == "sql_transaction" && e.TransactionType == "User").ToList();

                report.AppendLine();
                report.AppendLine($"**{scenario.Variant}**: {requests.Count} request(s); explicit transaction events: {Describe(userTransactions)}");
                report.AppendLine();
                foreach (var shape in requests.GroupBy(r => StatementShape.From(r.Text)))
                {
                    report.AppendLine($"- x{shape.Count()}, {shape.Key.ParameterCount} parameter(s), SQL length {shape.Key.Sql.Length}");
                    report.AppendLine($"  - SQL: `{Shorten(shape.Key.Sql)}`");
                    if (shape.Key.Declarations.Length > 0)
                    {
                        report.AppendLine($"  - Parameters: `{Shorten(shape.Key.Declarations)}`");
                    }
                }
            }
        }
    }

    /// <summary>
    /// ID lists and the plan cache. Sequence "same length" changes the values of a 10-ID list;
    /// sequence "lengths 1-100" changes the cardinality. The plan cache of the lab database
    /// (never the global cache) is cleared before each sequence, so the cached plans counted
    /// afterwards are the ones that sequence compiled.
    /// </summary>
    private static async Task PlanCacheAsync(string connectionString, StringBuilder report)
    {
        var variants = new (string Name, Func<string, int[], Task> Run)[]
        {
            ("Dapper", (cs, ids) => DapperQueries.GetProductsByIdsAsync(cs, ids)),
            ("EfDefault", (cs, ids) => Ef(cs, db => EfQueries.GetProductsByIdsAsync(db, ids))),
            ("EfJson", (cs, ids) => Ef(cs, db => EfQueries.GetProductsByIdsJsonAsync(db, ids))),
        };
        var sequences = new (string Name, int[][] Lists)[]
        {
            ("same length (10 IDs), 20 different value sets", [.. Enumerable.Range(0, 20).Select(shift => ProductsByIdsBenchmarks.SparseIds(10).Select(id => id + shift).ToArray())]),
            ("lengths 1 to 100, one execution each", [.. Enumerable.Range(1, 100).Select(ProductsByIdsBenchmarks.SparseIds)]),
        };

        report.AppendLine();
        report.AppendLine("## ID lists: cardinality and plan cache");
        report.AppendLine();
        report.AppendLine("Cached plans and use counts come from `sys.dm_exec_cached_plans` for this database after each sequence; estimated and actual rows come from the `query_post_execution_showplan` event of each execution.");
        report.AppendLine();
        report.AppendLine("| Variant | Sequence | Executions | Distinct SQL texts | Parameters (min-max) | Cached plans | Plan uses | Cache size (KB) | Estimated rows (min-max) | Actual rows (min-max) |");
        report.AppendLine("|---|---|---:|---:|---|---:|---:|---:|---|---|");

        foreach (var (variantName, run) in variants)
        {
            foreach (var (sequenceName, lists) in sequences)
            {
                var capture = new EventCapture(connectionString);
                await run(connectionString, lists[0]);
                await ExecuteAsync(connectionString, "ALTER DATABASE SCOPED CONFIGURATION CLEAR PROCEDURE_CACHE;");
                await capture.StartAsync(withPlans: true);

                var tagged = capture.Tagged("ids");
                foreach (var ids in lists)
                {
                    await run(tagged, ids);
                }

                var cache = await CachedPlansAsync(connectionString);
                var events = await capture.StopAndReadAsync();
                var shapes = events.Where(IsRequest).Select(e => StatementShape.From(e.Text)).ToList();
                var plans = events.Where(e => e.Plan is not null && IsProductQueryPlan(e.Plan)).Select(e => RootRows(e.Plan!)).Where(r => r is not null).Select(r => r!.Value).ToList();

                report.AppendLine(string.Create(CultureInfo.InvariantCulture,
                    $"| {variantName} | {sequenceName} | {lists.Length} | {shapes.Distinct().Count()} | {Range(shapes.Select(s => (double)s.ParameterCount))} | {cache.Plans} | {cache.Uses} | {cache.SizeKb} | {Range(plans.Select(p => p.Estimated))} | {Range(plans.Select(p => p.Actual))} |"));
            }
        }
    }

    private static List<Scenario> Scenarios()
    {
        const int id = 421, category = 3;
        var maxLengthName = SeedData.ProductName(SeedData.MaxLengthProductId);
        var ids10 = ProductsByIdsBenchmarks.SparseIds(10);
        var ids100 = ProductsByIdsBenchmarks.SparseIds(100);
        var single = new NewProduct("Inserted product", WritePartition.InsertSingleCategory, 12.34m, 5);
        var batch100 = InsertBatchBenchmarks.BuildInput(100);
        var batch1000 = InsertBatchBenchmarks.BuildInput(1_000);

        return
        [
            new("ProductByIdDto", "AdoNet", cs => AdoNetQueries.GetProductDtoByIdAsync(cs, id)),
            new("ProductByIdDto", "Dapper", cs => DapperQueries.GetProductDtoByIdAsync(cs, id)),
            new("ProductByIdDto", "Ef", cs => Ef(cs, db => EfQueries.GetProductDtoByIdAsync(db, id))),
            new("ProductByIdDto", "EfCompiled", cs => Ef(cs, db => EfQueries.GetProductDtoByIdCompiledAsync(db, id))),

            new("ProductByIdEntity", "Dapper", cs => DapperQueries.GetProductByIdAsync(cs, id)),
            new("ProductByIdEntity", "EfTracking", cs => Ef(cs, db => EfQueries.GetProductByIdTrackingAsync(db, id))),
            new("ProductByIdEntity", "EfNoTracking", cs => Ef(cs, db => EfQueries.GetProductByIdNoTrackingAsync(db, id))),

            new("ProductsByName (100-character name)", "Dapper", cs => DapperQueries.GetProductsByNameAsync(cs, maxLengthName)),
            new("ProductsByName (100-character name)", "Ef", cs => Ef(cs, db => EfQueries.GetProductsByNameAsync(db, maxLengthName))),

            new("ProductsByIds (10)", "Dapper", cs => DapperQueries.GetProductsByIdsAsync(cs, ids10)),
            new("ProductsByIds (10)", "EfDefault", cs => Ef(cs, db => EfQueries.GetProductsByIdsAsync(db, ids10))),
            new("ProductsByIds (10)", "EfJson", cs => Ef(cs, db => EfQueries.GetProductsByIdsJsonAsync(db, ids10))),
            new("ProductsByIds (100)", "Dapper", cs => DapperQueries.GetProductsByIdsAsync(cs, ids100)),
            new("ProductsByIds (100)", "EfDefault", cs => Ef(cs, db => EfQueries.GetProductsByIdsAsync(db, ids100))),
            new("ProductsByIds (100)", "EfJson", cs => Ef(cs, db => EfQueries.GetProductsByIdsJsonAsync(db, ids100))),

            new("ProductPage (size 20, offset 1000)", "AdoNet", cs => AdoNetQueries.GetProductPageAsync(cs, category, 1_000, 20)),
            new("ProductPage (size 20, offset 1000)", "Dapper", cs => DapperQueries.GetProductPageAsync(cs, category, 1_000, 20)),
            new("ProductPage (size 20, offset 1000)", "Ef", cs => Ef(cs, db => EfQueries.GetProductPageAsync(db, category, 1_000, 20))),
            new("ProductPage (size 20, offset 1000)", "EfCompiled", cs => Ef(cs, db => EfQueries.GetProductPageCompiledAsync(db, category, 1_000, 20))),

            new("VolumeDto (1000)", "Dapper", cs => DapperQueries.GetProductDtosUpToIdAsync(cs, 1_000)),
            new("VolumeDto (1000)", "Ef", cs => Ef(cs, db => EfQueries.GetProductDtosUpToIdAsync(db, 1_000))),

            new("VolumeEntity (1000)", "Dapper", cs => DapperQueries.GetProductsUpToIdAsync(cs, 1_000)),
            new("VolumeEntity (1000)", "EfTracking", cs => Ef(cs, db => EfQueries.GetProductsUpToIdTrackingAsync(db, 1_000))),
            new("VolumeEntity (1000)", "EfNoTracking", cs => Ef(cs, db => EfQueries.GetProductsUpToIdNoTrackingAsync(db, 1_000))),

            new("IdenticalSqlById", "Dapper", cs => DapperQueries.GetProductDtoByIdAsync(cs, id)),
            new("IdenticalSqlById", "EfSqlQuery", cs => Ef(cs, db => EfQueries.GetProductDtoByIdSqlAsync(db, id))),
            new("IdenticalSqlPage", "Dapper", cs => DapperQueries.GetProductPageAsync(cs, category, 0, 100)),
            new("IdenticalSqlPage", "EfSqlQuery", cs => Ef(cs, db => EfQueries.GetProductPageSqlAsync(db, category, 0, 100))),

            new("OrderWithItems (100)", "Dapper", cs => DapperQueries.GetOrdersWithItemsAsync(cs, 100)),
            new("OrderWithItems (100)", "EfInclude", cs => Ef(cs, db => EfQueries.GetOrdersWithItemsAsync(db, 100))),
            new("OrderWithItems (100)", "EfSplit", cs => Ef(cs, db => EfQueries.GetOrdersWithItemsSplitAsync(db, 100))),

            new("InsertSingle", "Dapper", cs => DapperQueries.InsertProductAsync(cs, single), WritePartition.InsertSingleCategory),
            new("InsertSingle", "Ef", cs => Ef(cs, db => EfQueries.InsertProductAsync(db, single)), WritePartition.InsertSingleCategory),

            new("InsertBatch (100)", "DapperLoop", cs => DapperQueries.InsertProductsLoopAsync(cs, batch100), WritePartition.InsertBatchCategory),
            new("InsertBatch (100)", "DapperTvp", cs => DapperQueries.InsertProductsTvpAsync(cs, batch100), WritePartition.InsertBatchCategory),
            new("InsertBatch (100)", "EfSaveChanges", cs => Ef(cs, db => EfQueries.InsertProductsAsync(db, batch100)), WritePartition.InsertBatchCategory),
            new("InsertBatch (1000)", "DapperLoop", cs => DapperQueries.InsertProductsLoopAsync(cs, batch1000), WritePartition.InsertBatchCategory),
            new("InsertBatch (1000)", "DapperTvp", cs => DapperQueries.InsertProductsTvpAsync(cs, batch1000), WritePartition.InsertBatchCategory),
            new("InsertBatch (1000)", "EfSaveChanges", cs => Ef(cs, db => EfQueries.InsertProductsAsync(db, batch1000)), WritePartition.InsertBatchCategory),

            new("UpdateSingle", "Dapper", cs => DapperQueries.UpdateProductPriceAsync(cs, WritePartition.UpdateSingleProductId, 1m), WritePartition.UpdateSingleCategory),
            new("UpdateSingle", "Ef", cs => Ef(cs, db => EfQueries.UpdateProductPriceAsync(db, WritePartition.UpdateSingleProductId, 1m)), WritePartition.UpdateSingleCategory),

            new("UpdateSet (100)", "Dapper", cs => DapperQueries.UpdatePricesByCategoryAsync(cs, WritePartition.UpdateSet100Category, 1m), WritePartition.UpdateSet100Category),
            new("UpdateSet (100)", "Ef", cs => Ef(cs, db => EfQueries.UpdatePricesByCategoryAsync(db, WritePartition.UpdateSet100Category, 1m)), WritePartition.UpdateSet100Category),

            new("DeleteSet (100)", "Dapper", cs => DapperQueries.DeleteProductsByCategoryAsync(cs, WritePartition.DeleteSet100Category), WritePartition.DeleteSet100Category),
            new("DeleteSet (100)", "Ef", cs => Ef(cs, db => EfQueries.DeleteProductsByCategoryAsync(db, WritePartition.DeleteSet100Category)), WritePartition.DeleteSet100Category),
        ];
    }

    private static async Task Ef(string connectionString, Func<BenchDbContext, Task> run)
    {
        await using var db = new BenchDbContext(BenchDbContext.CreateOptions(connectionString));
        await run(db);
    }

    private static async Task RestoreAsync(string connectionString, int? categoryId, bool all = false)
    {
        if (categoryId is null && !all)
        {
            return;
        }

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("dbo.RestoreWritePartition", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = all ? DBNull.Value : categoryId;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<(int Plans, long Uses, long SizeKb)> CachedPlansAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("""
            SELECT COUNT(*), COALESCE(SUM(CAST(cp.usecounts AS bigint)), 0), COALESCE(SUM(CAST(cp.size_in_bytes AS bigint)), 0) / 1024
            FROM sys.dm_exec_cached_plans AS cp
            CROSS APPLY sys.dm_exec_plan_attributes(cp.plan_handle) AS pa
            CROSS APPLY sys.dm_exec_sql_text(cp.plan_handle) AS st
            WHERE pa.attribute = 'dbid' AND CAST(pa.value AS int) = DB_ID()
              AND cp.objtype = 'Prepared' AND st.text LIKE '%Products%';
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (reader.GetInt32(0), reader.GetInt64(1), reader.GetInt64(2));
    }

    /// <summary>Estimated and actual rows of the root operator of an actual execution plan.</summary>
    private static (double Estimated, double Actual)? RootRows(XElement plan)
    {
        var root = plan.Descendants().FirstOrDefault(e => e.Name.LocalName == "RelOp");
        if (root is null || root.Attribute("EstimateRows") is not { } estimate)
        {
            return null;
        }

        var actual = root.Elements().Where(e => e.Name.LocalName == "RunTimeInformation")
            .SelectMany(e => e.Elements())
            .Sum(e => double.Parse((string?)e.Attribute("ActualRows") ?? "0", CultureInfo.InvariantCulture));
        return (double.Parse(estimate.Value, CultureInfo.InvariantCulture), actual);
    }

    /// <summary>
    /// A request the client sent. sp_reset_connection is excluded: SqlClient piggybacks the
    /// reset of a pooled connection on its next request, so it is not a separate round trip.
    /// </summary>
    private static bool IsRequest(CapturedEvent e) =>
        e.Name is "rpc_completed" or "sql_batch_completed"
        && !e.Text.StartsWith("exec sp_reset_connection", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Keeps the plans of the product queries. Automatic statistics refreshes (StatMan) also
    /// run on the tagged session after the cache is cleared; their root operator is an
    /// aggregate, which no product query here has. Extended Events plans carry no statement
    /// text, so the plan body is the only way to tell them apart.
    /// </summary>
    private static bool IsProductQueryPlan(XElement plan)
    {
        var root = plan.Descendants().FirstOrDefault(e => e.Name.LocalName == "RelOp");
        return (string?)root?.Attribute("LogicalOp") != "Aggregate"
            && plan.ToString(SaveOptions.DisableFormatting).Contains("[Products]", StringComparison.Ordinal);
    }

    private static string Describe(List<CapturedEvent> transactions) =>
        transactions.Count == 0
            ? "none"
            : string.Join(", ", transactions.GroupBy(t => t.TransactionState).Select(g => $"{g.Key} x{g.Count()}"));

    private static string Range(IEnumerable<double> values)
    {
        var list = values.ToList();
        if (list.Count == 0)
        {
            return "not captured";
        }

        var (min, max) = (list.Min(), list.Max());
        return min == max
            ? min.ToString("0.##", CultureInfo.InvariantCulture)
            : string.Create(CultureInfo.InvariantCulture, $"{min:0.##}-{max:0.##}");
    }

    private static string Shorten(string text)
    {
        var flat = text.ReplaceLineEndings(" ").Replace('`', '\'');
        return flat.Length <= MaxSqlLength ? flat : flat[..MaxSqlLength] + $" ... [{flat.Length} characters]";
    }
}
