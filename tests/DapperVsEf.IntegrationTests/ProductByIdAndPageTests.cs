using DapperVsEf.Contracts;
using DapperVsEf.Data;
using Xunit;

namespace DapperVsEf.IntegrationTests;

public class ProductByIdAndPageTests
{
    private const int CategoryId = 3;

    [Theory]
    [InlineData(1)]
    [InlineData(421)]
    [InlineData(SeedData.UnicodeProductId)]
    [InlineData(SeedData.MaxLengthProductId)]
    public async Task ById_every_variant_returns_the_seeded_product(int id)
    {
        var expected = SeedData.Product(id);

        foreach (var (variant, actual) in await ByIdVariantsAsync(id))
        {
            Assert.True(expected == actual, $"{variant}: expected {expected}, got {actual}");
        }
    }

    [Fact]
    public async Task ById_every_variant_returns_null_for_a_missing_product()
    {
        foreach (var (variant, actual) in await ByIdVariantsAsync(-1))
        {
            Assert.True(actual is null, $"{variant}: expected null, got {actual}");
        }
    }

    [Fact]
    public async Task ById_keeps_the_decimal_precision_of_the_price()
    {
        var product = await DapperQueries.GetProductDtoByIdAsync(TestDb.ConnectionString, 421);

        Assert.NotNull(product);
        Assert.Equal(SeedData.ProductPrice(421), product.Price);
        Assert.Equal(2, product.Price.Scale);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(20, 20)]
    [InlineData(0, 100)]
    [InlineData(45, 20)]
    public async Task Page_every_variant_returns_the_seeded_rows_ordered_by_id(int offset, int pageSize)
    {
        var expected = Enumerable.Range(1, TestDb.Profile.Products)
            .Where(id => SeedData.ProductCategoryId(id) == CategoryId)
            .Skip(offset)
            .Take(pageSize)
            .Select(SeedData.Product)
            .ToList();
        Assert.NotEmpty(expected);

        foreach (var (variant, actual) in await PageVariantsAsync(offset, pageSize))
        {
            Assert.True(expected.SequenceEqual(actual), $"{variant}: page differs from the seed");
        }
    }

    [Fact]
    public async Task Page_every_variant_returns_an_empty_page_past_the_last_row()
    {
        foreach (var (variant, actual) in await PageVariantsAsync(offset: 1_000, pageSize: 20))
        {
            Assert.True(actual.Count == 0, $"{variant}: expected an empty page, got {actual.Count} rows");
        }
    }

    private static async Task<List<(string Variant, ProductDto? Product)>> ByIdVariantsAsync(int id)
    {
        await using var db = TestDb.Context();
        return
        [
            ("AdoNet", await AdoNetQueries.GetProductDtoByIdAsync(TestDb.ConnectionString, id)),
            ("Dapper", await DapperQueries.GetProductDtoByIdAsync(TestDb.ConnectionString, id)),
            ("Ef", await EfQueries.GetProductDtoByIdAsync(db, id)),
            ("EfCompiled", await EfQueries.GetProductDtoByIdCompiledAsync(db, id)),
        ];
    }

    private static async Task<List<(string Variant, List<ProductDto> Page)>> PageVariantsAsync(int offset, int pageSize)
    {
        await using var db = TestDb.Context();
        return
        [
            ("AdoNet", await AdoNetQueries.GetProductPageAsync(TestDb.ConnectionString, CategoryId, offset, pageSize)),
            ("Dapper", await DapperQueries.GetProductPageAsync(TestDb.ConnectionString, CategoryId, offset, pageSize)),
            ("Ef", await EfQueries.GetProductPageAsync(db, CategoryId, offset, pageSize)),
            ("EfCompiled", await EfQueries.GetProductPageCompiledAsync(db, CategoryId, offset, pageSize)),
        ];
    }
}
