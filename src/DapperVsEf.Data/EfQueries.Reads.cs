using System.Data;
using DapperVsEf.Contracts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DapperVsEf.Data;

public static partial class EfQueries
{
    /// <summary>Full entity, tracked by the context (the default behavior).</summary>
    public static Task<Product?> GetProductByIdTrackingAsync(BenchDbContext db, int id) =>
        db.Products.SingleOrDefaultAsync(p => p.Id == id);

    public static Task<Product?> GetProductByIdNoTrackingAsync(BenchDbContext db, int id) =>
        db.Products.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id);

    public static Task<List<ProductDto>> GetProductsByNameAsync(BenchDbContext db, string name) =>
        db.Products
            .Where(p => p.Name == name)
            .OrderBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock))
            .ToListAsync();

    /// <summary>EF Core 10 default translation: one scalar parameter per value, padded.</summary>
    public static Task<List<ProductDto>> GetProductsByIdsAsync(BenchDbContext db, int[] ids) =>
        db.Products
            .Where(p => ids.Contains(p.Id))
            .OrderBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock))
            .ToListAsync();

    /// <summary>Single JSON array parameter read with OPENJSON.</summary>
    public static Task<List<ProductDto>> GetProductsByIdsJsonAsync(BenchDbContext db, int[] ids) =>
        db.Products
            .Where(p => EF.Parameter(ids).Contains(p.Id))
            .OrderBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock))
            .ToListAsync();

    public static Task<List<ProductDto>> GetProductDtosUpToIdAsync(BenchDbContext db, int maxId) =>
        db.Products
            .Where(p => p.Id <= maxId)
            .OrderBy(p => p.Id)
            .Select(p => new ProductDto(p.Id, p.Name, p.CategoryId, p.Price, p.Stock))
            .ToListAsync();

    public static Task<List<Product>> GetProductsUpToIdTrackingAsync(BenchDbContext db, int maxId) =>
        db.Products.Where(p => p.Id <= maxId).OrderBy(p => p.Id).ToListAsync();

    public static Task<List<Product>> GetProductsUpToIdNoTrackingAsync(BenchDbContext db, int maxId) =>
        db.Products.AsNoTracking().Where(p => p.Id <= maxId).OrderBy(p => p.Id).ToListAsync();

    /// <summary>
    /// The exact SQL text and parameter that Dapper sends, through EF's unmapped-type SQL query.
    /// Not composed with LINQ, so EF does not wrap the text in a subquery.
    /// </summary>
    public static async Task<ProductDto?> GetProductDtoByIdSqlAsync(BenchDbContext db, int id)
    {
        ProductDto? result = null;
        var rows = db.Database.SqlQueryRaw<ProductDto>(Sql.ProductById, IntParameter("@Id", id)).AsAsyncEnumerable();
        await foreach (var row in rows)
        {
            if (result is not null)
            {
                throw new InvalidOperationException("Sequence contains more than one element.");
            }

            result = row;
        }

        return result;
    }

    public static Task<List<ProductDto>> GetProductPageSqlAsync(BenchDbContext db, int categoryId, int offset, int pageSize) =>
        db.Database
            .SqlQueryRaw<ProductDto>(
                Sql.ProductPage,
                IntParameter("@CategoryId", categoryId),
                IntParameter("@Offset", offset),
                IntParameter("@PageSize", pageSize))
            .ToListAsync();

    /// <summary>Orders with items through Include in a single JOIN query.</summary>
    public static async Task<List<OrderDto>> GetOrdersWithItemsAsync(BenchDbContext db, int maxOrderId)
    {
        var orders = await db.Orders
            .AsNoTracking()
            .Where(o => o.Id <= maxOrderId)
            .OrderBy(o => o.Id)
            .Include(o => o.Items.OrderBy(i => i.Id))
            .ToListAsync();
        return ToDtos(orders);
    }

    /// <summary>Orders with items through Include split into one query per collection.</summary>
    public static async Task<List<OrderDto>> GetOrdersWithItemsSplitAsync(BenchDbContext db, int maxOrderId)
    {
        var orders = await db.Orders
            .AsNoTracking()
            .Where(o => o.Id <= maxOrderId)
            .OrderBy(o => o.Id)
            .Include(o => o.Items.OrderBy(i => i.Id))
            .AsSplitQuery()
            .ToListAsync();
        return ToDtos(orders);
    }

    private static List<OrderDto> ToDtos(List<Order> orders)
    {
        var result = new List<OrderDto>(orders.Count);
        foreach (var order in orders)
        {
            var items = new List<OrderItemDto>(order.Items.Count);
            foreach (var item in order.Items)
            {
                items.Add(new OrderItemDto(item.Id, item.OrderId, item.ProductId, item.Quantity, item.UnitPrice));
            }

            result.Add(new OrderDto(order.Id, order.CustomerId, order.CreatedAt, order.Status, items));
        }

        return result;
    }

    private static SqlParameter IntParameter(string name, int value) => new(name, SqlDbType.Int) { Value = value };
}
