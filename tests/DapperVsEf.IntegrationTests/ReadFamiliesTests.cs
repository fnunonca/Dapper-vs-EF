using DapperVsEf.Contracts;
using DapperVsEf.Data;
using Xunit;

namespace DapperVsEf.IntegrationTests;

public class ReadFamiliesTests
{
    private const int CategoryId = 3;

    [Theory]
    [InlineData(421)]
    [InlineData(SeedData.UnicodeProductId)]
    public async Task Entity_by_id_every_variant_returns_the_seeded_product(int id)
    {
        await using var db = TestDb.Context();
        var expected = SeedData.Product(id);

        Assert.Equal(expected, ToDto(await DapperQueries.GetProductByIdAsync(TestDb.ConnectionString, id)));
        Assert.Equal(expected, ToDto(await EfQueries.GetProductByIdTrackingAsync(db, id)));
        Assert.Equal(expected, ToDto(await EfQueries.GetProductByIdNoTrackingAsync(db, id)));
    }

    [Fact]
    public async Task Entity_by_id_every_variant_returns_null_for_a_missing_product()
    {
        await using var db = TestDb.Context();

        Assert.Null(await DapperQueries.GetProductByIdAsync(TestDb.ConnectionString, -1));
        Assert.Null(await EfQueries.GetProductByIdTrackingAsync(db, -1));
        Assert.Null(await EfQueries.GetProductByIdNoTrackingAsync(db, -1));
    }

    [Theory]
    [InlineData(421)]
    [InlineData(SeedData.UnicodeProductId)]
    [InlineData(SeedData.MaxLengthProductId)]
    public async Task By_name_matches_plain_unicode_and_maximum_length_names(int id)
    {
        await using var db = TestDb.Context();
        var name = SeedData.ProductName(id);
        List<ProductDto> expected = [SeedData.Product(id)];

        Assert.Equal(expected, await DapperQueries.GetProductsByNameAsync(TestDb.ConnectionString, name));
        Assert.Equal(expected, await EfQueries.GetProductsByNameAsync(db, name));
    }

    [Fact]
    public void Maximum_length_name_fills_the_declared_column_size()
    {
        Assert.Equal(ColumnSizes.ProductName, SeedData.ProductName(SeedData.MaxLengthProductId).Length);
    }

    [Fact]
    public async Task By_name_returns_nothing_for_an_absent_name()
    {
        await using var db = TestDb.Context();

        Assert.Empty(await DapperQueries.GetProductsByNameAsync(TestDb.ConnectionString, "Missing product"));
        Assert.Empty(await EfQueries.GetProductsByNameAsync(db, "Missing product"));
    }

    public static TheoryData<string, int[]> IdLists => new()
    {
        { "10 sparse", Sparse(10) },
        { "100 sparse", Sparse(100) },
        { "empty", [] },
        { "duplicates", [5, 5, 9, 9, 9] },
        { "absent", [-1, 999_999] },
        { "mixed", [7, -1, 1, 7, 999_999, 421] },
    };

    [Theory]
    [MemberData(nameof(IdLists))]
    public async Task By_ids_every_variant_returns_each_existing_product_once_ordered_by_id(string label, int[] ids)
    {
        await using var db = TestDb.Context();
        var expected = ids.Distinct().Where(id => id >= 1 && id <= TestDb.Profile.Products).Order().Select(SeedData.Product).ToList();

        Assert.True(expected.SequenceEqual(await DapperQueries.GetProductsByIdsAsync(TestDb.ConnectionString, ids)), $"Dapper, {label}");
        Assert.True(expected.SequenceEqual(await EfQueries.GetProductsByIdsAsync(db, ids)), $"EfDefault, {label}");
        Assert.True(expected.SequenceEqual(await EfQueries.GetProductsByIdsJsonAsync(db, ids)), $"EfJson, {label}");
    }

    [Theory]
    [InlineData(100)]
    [InlineData(1_000)]
    public async Task Volume_every_variant_returns_the_first_rows_of_the_seed(int rows)
    {
        await using var db = TestDb.Context();
        var expected = Enumerable.Range(1, rows).Select(SeedData.Product).ToList();

        Assert.True(expected.SequenceEqual(await DapperQueries.GetProductDtosUpToIdAsync(TestDb.ConnectionString, rows)), "Dapper DTO");
        Assert.True(expected.SequenceEqual(await EfQueries.GetProductDtosUpToIdAsync(db, rows)), "EF DTO");
        Assert.True(expected.SequenceEqual((await DapperQueries.GetProductsUpToIdAsync(TestDb.ConnectionString, rows)).Select(ToDto)), "Dapper entity");
        Assert.True(expected.SequenceEqual((await EfQueries.GetProductsUpToIdTrackingAsync(db, rows)).Select(ToDto)), "EF tracking");
        Assert.True(expected.SequenceEqual((await EfQueries.GetProductsUpToIdNoTrackingAsync(db, rows)).Select(ToDto)), "EF no tracking");
    }

    [Fact]
    public async Task Volume_never_reads_the_reserved_write_partition()
    {
        var rows = await DapperQueries.GetProductDtosUpToIdAsync(TestDb.ConnectionString, 10_000);

        Assert.Equal(TestDb.Profile.Products, rows.Count);
    }

    [Fact]
    public async Task Identical_sql_returns_the_same_rows_through_dapper_and_ef()
    {
        await using var db = TestDb.Context();

        Assert.Equal(SeedData.Product(421), await EfQueries.GetProductDtoByIdSqlAsync(db, 421));
        Assert.Null(await EfQueries.GetProductDtoByIdSqlAsync(db, -1));

        var dapperPage = await DapperQueries.GetProductPageAsync(TestDb.ConnectionString, CategoryId, 0, 20);
        Assert.Equal(20, dapperPage.Count);
        Assert.Equal(dapperPage, await EfQueries.GetProductPageSqlAsync(db, CategoryId, 0, 20));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task Orders_every_variant_returns_each_order_once_with_its_items_in_order(int orders)
    {
        await using var db = TestDb.Context();
        var expected = Enumerable.Range(1, orders).Select(ExpectedOrder).ToList();

        var variants = new (string Name, List<OrderDto> Orders)[]
        {
            ("Dapper", await DapperQueries.GetOrdersWithItemsAsync(TestDb.ConnectionString, orders)),
            ("EfInclude", await EfQueries.GetOrdersWithItemsAsync(db, orders)),
            ("EfSplit", await EfQueries.GetOrdersWithItemsSplitAsync(db, orders)),
        };

        foreach (var (name, actual) in variants)
        {
            Assert.True(expected.Count == actual.Count, $"{name}: expected {expected.Count} orders, got {actual.Count}");
            for (var i = 0; i < expected.Count; i++)
            {
                Assert.True(
                    (expected[i].Id, expected[i].CustomerId, expected[i].CreatedAt, expected[i].Status)
                    == (actual[i].Id, actual[i].CustomerId, actual[i].CreatedAt, actual[i].Status),
                    $"{name}: order header {expected[i].Id} differs");
                Assert.True(expected[i].Items.SequenceEqual(actual[i].Items), $"{name}: items of order {expected[i].Id} differ");
            }
        }
    }

    private static OrderDto ExpectedOrder(int id)
    {
        var firstItem = (id - 1) * SeedData.ItemsPerOrder + 1;
        var items = Enumerable.Range(firstItem, SeedData.ItemsPerOrder).Select(i => SeedData.OrderItem(i, TestDb.Profile)).ToList();
        return new OrderDto(id, SeedData.OrderCustomerId(id, TestDb.Profile), SeedData.OrderCreatedAt(id), SeedData.OrderStatus(id), items);
    }

    private static int[] Sparse(int count) => [.. Enumerable.Range(0, count).Select(i => 1 + i * 9)];

    private static ProductDto? ToDto(Product? p) => p is null ? null : new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock);
}
