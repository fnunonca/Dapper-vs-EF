using DapperVsEf.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DapperVsEf.Data;

public static partial class EfQueries
{
    /// <summary>Add + SaveChangesAsync; a single statement runs in autocommit. Returns the generated ID.</summary>
    public static async Task<int> InsertProductAsync(BenchDbContext db, NewProduct product)
    {
        var entity = ToEntity(product);
        db.Products.Add(entity);
        await db.SaveChangesAsync();
        return entity.Id;
    }

    /// <summary>AddRange + SaveChangesAsync; the provider batches inside its own transaction.</summary>
    public static async Task<int> InsertProductsAsync(BenchDbContext db, IReadOnlyList<NewProduct> products)
    {
        var entities = new List<Product>(products.Count);
        foreach (var product in products)
        {
            entities.Add(ToEntity(product));
        }

        db.Products.AddRange(entities);
        return await db.SaveChangesAsync();
    }

    /// <summary>Tracked query, change the price, SaveChangesAsync; returns the affected rows.</summary>
    public static async Task<int> UpdateProductPriceAsync(BenchDbContext db, int id, decimal delta)
    {
        var product = await db.Products.SingleAsync(p => p.Id == id);
        product.Price += delta;
        return await db.SaveChangesAsync();
    }

    public static Task<int> UpdatePricesByCategoryAsync(BenchDbContext db, int categoryId, decimal delta) =>
        db.Products
            .Where(p => p.CategoryId == categoryId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Price, p => p.Price + delta));

    public static Task<int> DeleteProductsByCategoryAsync(BenchDbContext db, int categoryId) =>
        db.Products.Where(p => p.CategoryId == categoryId).ExecuteDeleteAsync();

    private static Product ToEntity(NewProduct product) =>
        new() { Name = product.Name, CategoryId = product.CategoryId, Price = product.Price, Stock = product.Stock };
}
