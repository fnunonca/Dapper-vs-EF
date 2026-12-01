using DapperVsEf.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DapperVsEf.Data;

/// <summary>
/// EF Core variants. The caller creates and disposes the context, so benchmarks can swap a
/// plain context for a pooled one without changing the query.
/// </summary>
public static partial class EfQueries
{
    private static readonly Func<BenchDbContext, int, Task<ProductDto?>> ProductDtoByIdCompiled =
        EF.CompileAsyncQuery((BenchDbContext db, int id) => db.Products
            .Where(p => p.Id == id)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock))
            .SingleOrDefault());

    private static readonly Func<BenchDbContext, int, int, int, IAsyncEnumerable<ProductDto>> ProductPageCompiled =
        EF.CompileAsyncQuery((BenchDbContext db, int categoryId, int offset, int pageSize) => db.Products
            .Where(p => p.CategoryId == categoryId)
            .OrderBy(p => p.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock)));

    public static Task<ProductDto?> GetProductDtoByIdAsync(BenchDbContext db, int id) =>
        db.Products
            .Where(p => p.Id == id)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock))
            .SingleOrDefaultAsync();

    public static Task<ProductDto?> GetProductDtoByIdCompiledAsync(BenchDbContext db, int id) =>
        ProductDtoByIdCompiled(db, id);

    public static Task<List<ProductDto>> GetProductPageAsync(BenchDbContext db, int categoryId, int offset, int pageSize) =>
        db.Products
            .Where(p => p.CategoryId == categoryId)
            .OrderBy(p => p.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock))
            .ToListAsync();

    public static async Task<List<ProductDto>> GetProductPageCompiledAsync(BenchDbContext db, int categoryId, int offset, int pageSize)
    {
        var result = new List<ProductDto>(pageSize);
        await foreach (var product in ProductPageCompiled(db, categoryId, offset, pageSize))
        {
            result.Add(product);
        }

        return result;
    }
}
