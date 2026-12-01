using Dapper;
using DapperVsEf.Contracts;
using DapperVsEf.Data;
using Microsoft.Data.SqlClient;
using Xunit;

namespace DapperVsEf.IntegrationTests;

/// <summary>Every test starts from, and leaves behind, the restored write partition.</summary>
public sealed class WriteFamiliesTests : IDisposable
{
    private const int Batch = WritePartition.InsertBatchCategory;

    public WriteFamiliesTests() => RestorePartition();

    public void Dispose() => RestorePartition();

    [Fact]
    public void Restored_partition_matches_the_layout_declared_in_contracts()
    {
        Assert.Equal(100, Rows(WritePartition.UpdateSet100Category).Count);
        Assert.Equal(1_000, Rows(WritePartition.UpdateSet1000Category).Count);
        Assert.Equal(100, Rows(WritePartition.DeleteSet100Category).Count);
        Assert.Equal(1_000, Rows(WritePartition.DeleteSet1000Category).Count);
        Assert.Empty(Rows(WritePartition.InsertSingleCategory));
        Assert.Empty(Rows(Batch));

        var single = Assert.Single(Rows(WritePartition.UpdateSingleCategory));
        Assert.Equal(WritePartition.UpdateSingleProductId, single.Id);
        Assert.Equal(WritePartition.InitialPrice(0), single.Price);
        Assert.Equal(WritePartition.InitialStock, single.Stock);

        var prices = Rows(WritePartition.UpdateSet1000Category).Select(p => p.Price);
        Assert.Equal(Enumerable.Range(0, 1_000).Select(WritePartition.InitialPrice), prices);
    }

    [Theory]
    [InlineData("Dapper")]
    [InlineData("Ef")]
    public async Task Insert_single_persists_the_row_and_returns_its_generated_id(string variant)
    {
        var input = new NewProduct("Ünïcode insert 東京", WritePartition.InsertSingleCategory, 1234.56m, 7);

        int id;
        if (variant == "Dapper")
        {
            id = await DapperQueries.InsertProductAsync(TestDb.ConnectionString, input);
        }
        else
        {
            await using var db = TestDb.Context();
            id = await EfQueries.InsertProductAsync(db, input);
        }

        var stored = Assert.Single(Rows(WritePartition.InsertSingleCategory));
        Assert.Equal(new ProductDto(id, input.Name, input.CategoryId, input.Price, input.Stock), stored);
        Assert.True(id > 0);
    }

    [Theory]
    [InlineData("DapperLoop", 100)]
    [InlineData("DapperTvp", 100)]
    [InlineData("EfSaveChanges", 100)]
    [InlineData("DapperLoop", 1_000)]
    [InlineData("DapperTvp", 1_000)]
    [InlineData("EfSaveChanges", 1_000)]
    public async Task Insert_batch_every_strategy_stores_the_same_content_and_returns_the_count(string variant, int rows)
    {
        var input = BatchInput(rows);

        Assert.Equal(rows, await InsertBatchAsync(variant, input));

        var stored = Rows(Batch).Select(p => new NewProduct(p.Name, p.CategoryId, p.Price, p.Stock)).OrderBy(p => p.Name, StringComparer.Ordinal);
        Assert.Equal(input.OrderBy(p => p.Name, StringComparer.Ordinal), stored);
    }

    [Theory]
    [InlineData("DapperLoop")]
    [InlineData("DapperTvp")]
    [InlineData("EfSaveChanges")]
    public async Task Insert_batch_is_atomic_when_one_row_violates_a_constraint(string variant)
    {
        var input = BatchInput(100);
        input[^1] = input[^1] with { Stock = -1 };

        await Assert.ThrowsAnyAsync<Exception>(() => InsertBatchAsync(variant, input));

        Assert.Empty(Rows(Batch));
    }

    [Theory]
    [InlineData("Dapper")]
    [InlineData("Ef")]
    public async Task Update_single_raises_only_the_price_of_that_product(string variant)
    {
        const int id = WritePartition.UpdateSingleProductId;

        int affected;
        if (variant == "Dapper")
        {
            affected = await DapperQueries.UpdateProductPriceAsync(TestDb.ConnectionString, id, 2.25m);
        }
        else
        {
            await using var db = TestDb.Context();
            affected = await EfQueries.UpdateProductPriceAsync(db, id, 2.25m);
        }

        Assert.Equal(1, affected);
        var stored = Assert.Single(Rows(WritePartition.UpdateSingleCategory));
        Assert.Equal(WritePartition.InitialPrice(0) + 2.25m, stored.Price);
        Assert.Equal(WritePartition.InitialStock, stored.Stock);
    }

    [Theory]
    [InlineData("Dapper", 100)]
    [InlineData("Ef", 100)]
    [InlineData("Dapper", 1_000)]
    [InlineData("Ef", 1_000)]
    public async Task Update_set_raises_every_qualified_price_and_nothing_else(string variant, int rows)
    {
        var category = WritePartition.UpdateSetCategory(rows);
        var untouched = WritePartition.UpdateSetCategory(rows == 100 ? 1_000 : 100);

        int affected;
        if (variant == "Dapper")
        {
            affected = await DapperQueries.UpdatePricesByCategoryAsync(TestDb.ConnectionString, category, 1.5m);
        }
        else
        {
            await using var db = TestDb.Context();
            affected = await EfQueries.UpdatePricesByCategoryAsync(db, category, 1.5m);
        }

        Assert.Equal(rows, affected);
        Assert.Equal(Enumerable.Range(0, rows).Select(n => WritePartition.InitialPrice(n) + 1.5m), Rows(category).Select(p => p.Price));
        Assert.All(Rows(untouched).Select((p, n) => (p.Price, n)), row => Assert.Equal(WritePartition.InitialPrice(row.n), row.Price));
    }

    [Theory]
    [InlineData("Dapper", 100)]
    [InlineData("Ef", 100)]
    [InlineData("Dapper", 1_000)]
    [InlineData("Ef", 1_000)]
    public async Task Delete_set_removes_every_qualified_row_and_nothing_else(string variant, int rows)
    {
        var category = WritePartition.DeleteSetCategory(rows);
        var untouched = WritePartition.DeleteSetCategory(rows == 100 ? 1_000 : 100);

        int affected;
        if (variant == "Dapper")
        {
            affected = await DapperQueries.DeleteProductsByCategoryAsync(TestDb.ConnectionString, category);
        }
        else
        {
            await using var db = TestDb.Context();
            affected = await EfQueries.DeleteProductsByCategoryAsync(db, category);
        }

        Assert.Equal(rows, affected);
        Assert.Empty(Rows(category));
        Assert.Equal(rows == 100 ? 1_000 : 100, Rows(untouched).Count);
    }

    private static async Task<int> InsertBatchAsync(string variant, List<NewProduct> input)
    {
        switch (variant)
        {
            case "DapperLoop":
                return await DapperQueries.InsertProductsLoopAsync(TestDb.ConnectionString, input);
            case "DapperTvp":
                return await DapperQueries.InsertProductsTvpAsync(TestDb.ConnectionString, input);
            default:
                await using (var db = TestDb.Context())
                {
                    return await EfQueries.InsertProductsAsync(db, input);
                }
        }
    }

    private static List<NewProduct> BatchInput(int rows) =>
        [.. Enumerable.Range(0, rows).Select(i => new NewProduct($"Batch ñ {i:D4}", Batch, 10.25m + i % 100, i % 50))];

    private static List<ProductDto> Rows(int categoryId)
    {
        using var connection = new SqlConnection(TestDb.ConnectionString);
        return connection.Query<ProductDto>(
            "SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE CategoryId = @categoryId ORDER BY Id",
            new { categoryId }).AsList();
    }

    private static void RestorePartition()
    {
        using var connection = new SqlConnection(TestDb.ConnectionString);
        connection.Execute("EXEC dbo.RestoreWritePartition;");
    }
}
