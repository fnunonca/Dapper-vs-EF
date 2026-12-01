using System.Data;
using System.Diagnostics;
using DapperVsEf.Contracts;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Database;

/// <summary>Creates, seeds and verifies one lab database using SqlClient and the SQL scripts only.</summary>
internal sealed class LabDatabase(string connectionString, SqlScripts scripts)
{
    private const int BulkChunk = 50_000;

    private const string ChecksumSql = """
        SELECT CONCAT(
            'customers=', (SELECT COUNT_BIG(*) FROM dbo.Customers), ':', (SELECT CHECKSUM_AGG(BINARY_CHECKSUM(Id, Name, Email)) FROM dbo.Customers),
            ';products=', (SELECT COUNT_BIG(*) FROM dbo.Products), ':', (SELECT CHECKSUM_AGG(BINARY_CHECKSUM(Id, Name, CategoryId, Price, Stock)) FROM dbo.Products),
            ';orders=', (SELECT COUNT_BIG(*) FROM dbo.Orders), ':', (SELECT CHECKSUM_AGG(BINARY_CHECKSUM(Id, CustomerId, CreatedAt, Status)) FROM dbo.Orders),
            ';orderItems=', (SELECT COUNT_BIG(*) FROM dbo.OrderItems), ':', (SELECT CHECKSUM_AGG(BINARY_CHECKSUM(Id, OrderId, ProductId, Quantity, UnitPrice)) FROM dbo.OrderItems));
        """;

    private readonly string _database = new SqlConnectionStringBuilder(connectionString).InitialCatalog;

    private string MasterConnectionString =>
        new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" }.ConnectionString;

    public async Task<int> PrepareAsync(SeedProfile profile, bool reset)
    {
        if (await ExistsAsync())
        {
            var mismatch = await DescribeMismatchAsync(profile);
            if (mismatch is null)
            {
                Console.WriteLine($"{_database}: already prepared with profile '{profile.Name}'; nothing to do.");
                return 0;
            }

            if (!reset)
            {
                Console.Error.WriteLine($"error: {_database} differs from the requested state: {mismatch}");
                Console.Error.WriteLine("Nothing was changed. Re-run with --reset to drop and recreate this lab database.");
                return 2;
            }

            Console.WriteLine($"{_database}: dropping ({mismatch})");
            await ExecuteMasterAsync($"ALTER DATABASE [{_database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_database}];");
        }

        var watch = Stopwatch.StartNew();
        await ExecuteMasterAsync($"""
            CREATE DATABASE [{_database}];
            ALTER DATABASE [{_database}] SET COMPATIBILITY_LEVEL = 160;
            ALTER DATABASE [{_database}] SET RECOVERY SIMPLE;
            """);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        foreach (var (_, batch) in scripts.Batches())
        {
            await ExecuteAsync(connection, batch);
        }

        await SeedAsync(connection, profile);
        await ExecuteAsync(connection, "EXEC dbo.RestoreWritePartition;");
        await ExecuteAsync(connection, """
            UPDATE STATISTICS dbo.Customers WITH FULLSCAN;
            UPDATE STATISTICS dbo.Products WITH FULLSCAN;
            UPDATE STATISTICS dbo.Orders WITH FULLSCAN;
            UPDATE STATISTICS dbo.OrderItems WITH FULLSCAN;
            """);

        var checksum = await ChecksumAsync(connection);
        await SetMetadataAsync(connection, "profile", profile.Name);
        await SetMetadataAsync(connection, "seed", SeedData.Seed.ToString());
        await SetMetadataAsync(connection, "schemaHash", scripts.Hash);
        await SetMetadataAsync(connection, "checksum", checksum);

        Console.WriteLine($"{_database}: prepared profile '{profile.Name}' in {watch.Elapsed.TotalSeconds:F1}s");
        Console.WriteLine($"checksum: {checksum}");
        return 0;
    }

    /// <summary>Fails when the data no longer matches the checksum recorded by prepare.</summary>
    public async Task<int> VerifyAsync()
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var expected = await GetMetadataAsync(connection, "checksum");
        var actual = await ChecksumAsync(connection);
        if (expected != actual)
        {
            Console.Error.WriteLine($"error: {_database} drifted from its prepared state.\n  expected: {expected}\n  actual:   {actual}");
            return 3;
        }

        Console.WriteLine($"{_database}: verified. checksum: {actual}");
        return 0;
    }

    public async Task<int> InfoAsync()
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        Console.WriteLine($"database: {_database}");
        Console.WriteLine($"version: {(await ScalarAsync(connection, "SELECT @@VERSION"))?.ReplaceLineEndings(" ")}");
        Console.WriteLine($"compatibilityLevel: {await ScalarAsync(connection, "SELECT CAST(compatibility_level AS varchar(10)) FROM sys.databases WHERE name = DB_NAME()")}");
        Console.WriteLine($"recoveryModel: {await ScalarAsync(connection, "SELECT recovery_model_desc FROM sys.databases WHERE name = DB_NAME()")}");
        Console.WriteLine($"maxServerMemoryMb: {await ScalarAsync(connection, "SELECT CAST(value_in_use AS varchar(20)) FROM sys.configurations WHERE name = 'max server memory (MB)'")}");
        Console.WriteLine($"visibleCpus: {await ScalarAsync(connection, "SELECT CAST(cpu_count AS varchar(10)) FROM sys.dm_os_sys_info")}");
        Console.WriteLine($"visibleMemoryMb: {await ScalarAsync(connection, "SELECT CAST(physical_memory_kb / 1024 AS varchar(20)) FROM sys.dm_os_sys_info")}");
        foreach (var key in new[] { "profile", "seed", "schemaHash", "checksum" })
        {
            Console.WriteLine($"{key}: {await GetMetadataAsync(connection, key)}");
        }

        Console.WriteLine($"currentChecksum: {await ChecksumAsync(connection)}");
        return 0;
    }

    private async Task<string?> DescribeMismatchAsync(SeedProfile profile)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        if (await ScalarAsync(connection, "SELECT CAST(OBJECT_ID('dbo.LabMetadata') AS varchar(20))") is null)
        {
            return "no lab metadata (not created by this tool)";
        }

        var currentProfile = await GetMetadataAsync(connection, "profile");
        if (currentProfile != profile.Name)
        {
            return $"profile is '{currentProfile}', requested '{profile.Name}'";
        }

        if (await GetMetadataAsync(connection, "schemaHash") != scripts.Hash)
        {
            return "schema scripts changed since it was prepared";
        }

        return await GetMetadataAsync(connection, "checksum") == await ChecksumAsync(connection)
            ? null
            : "data drifted from the recorded checksum";
    }

    private static async Task SeedAsync(SqlConnection connection, SeedProfile profile)
    {
        await BulkAsync(connection, "dbo.Customers", profile.Customers,
            [("Id", typeof(int)), ("Name", typeof(string)), ("Email", typeof(string))],
            id => [id, SeedData.CustomerName(id), SeedData.CustomerEmail(id)]);

        await BulkAsync(connection, "dbo.Products", profile.Products,
            [("Id", typeof(int)), ("Name", typeof(string)), ("CategoryId", typeof(int)), ("Price", typeof(decimal)), ("Stock", typeof(int))],
            id => [id, SeedData.ProductName(id), SeedData.ProductCategoryId(id), SeedData.ProductPrice(id), SeedData.ProductStock(id)]);

        await BulkAsync(connection, "dbo.Orders", profile.Orders,
            [("Id", typeof(int)), ("CustomerId", typeof(int)), ("CreatedAt", typeof(DateTime)), ("Status", typeof(string))],
            id => [id, SeedData.OrderCustomerId(id, profile), SeedData.OrderCreatedAt(id), SeedData.OrderStatus(id)]);

        await BulkAsync(connection, "dbo.OrderItems", profile.OrderItems,
            [("Id", typeof(int)), ("OrderId", typeof(int)), ("ProductId", typeof(int)), ("Quantity", typeof(int)), ("UnitPrice", typeof(decimal))],
            id =>
            {
                var item = SeedData.OrderItem(id, profile);
                return [item.Id, item.OrderId, item.ProductId, item.Quantity, item.UnitPrice];
            });
    }

    private static async Task BulkAsync(SqlConnection connection, string table, int count, (string Name, Type Type)[] columns, Func<int, object[]> row)
    {
        // KeepIdentity makes IDs deterministic; CheckConstraints keeps FK and CHECK constraints trusted.
        const SqlBulkCopyOptions options = SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.CheckConstraints | SqlBulkCopyOptions.TableLock;
        using var bulk = new SqlBulkCopy(connection, options, null) { DestinationTableName = table, BulkCopyTimeout = 0 };

        using var buffer = new DataTable();
        foreach (var (name, type) in columns)
        {
            buffer.Columns.Add(name, type);
            bulk.ColumnMappings.Add(name, name);
        }

        for (var id = 1; id <= count; id++)
        {
            buffer.Rows.Add(row(id));
            if (buffer.Rows.Count == BulkChunk || id == count)
            {
                await bulk.WriteToServerAsync(buffer);
                buffer.Clear();
            }
        }
    }

    private async Task<bool> ExistsAsync()
    {
        await using var master = new SqlConnection(MasterConnectionString);
        await master.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@name)", master);
        command.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = _database;
        return await command.ExecuteScalarAsync() is not (null or DBNull);
    }

    private async Task ExecuteMasterAsync(string sql)
    {
        await using var master = new SqlConnection(MasterConnectionString);
        await master.OpenAsync();
        await ExecuteAsync(master, sql);
    }

    private static async Task ExecuteAsync(SqlConnection connection, string sql)
    {
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 0 };
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string?> ScalarAsync(SqlConnection connection, string sql)
    {
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 0 };
        return await command.ExecuteScalarAsync() as string;
    }

    private static Task<string?> ChecksumAsync(SqlConnection connection) => ScalarAsync(connection, ChecksumSql);

    private static async Task<string?> GetMetadataAsync(SqlConnection connection, string key)
    {
        await using var command = new SqlCommand("SELECT [Value] FROM dbo.LabMetadata WHERE [Key] = @key", connection);
        command.Parameters.Add("@key", SqlDbType.VarChar, 50).Value = key;
        return await command.ExecuteScalarAsync() as string;
    }

    private static async Task SetMetadataAsync(SqlConnection connection, string key, string? value)
    {
        await using var command = new SqlCommand("""
            UPDATE dbo.LabMetadata SET [Value] = @value WHERE [Key] = @key;
            IF @@ROWCOUNT = 0 INSERT INTO dbo.LabMetadata ([Key], [Value]) VALUES (@key, @value);
            """, connection);
        command.Parameters.Add("@key", SqlDbType.VarChar, 50).Value = key;
        command.Parameters.Add("@value", SqlDbType.NVarChar, 400).Value = (object?)value ?? DBNull.Value;
        await command.ExecuteNonQueryAsync();
    }
}
