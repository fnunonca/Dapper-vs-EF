using Dapper;
using DapperVsEf.Contracts;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Data;

public static partial class DapperQueries
{
    /// <summary>Order columns before the split point of the multi-mapping query.</summary>
    public sealed record OrderHeader(int Id, int CustomerId, DateTime CreatedAt, string Status);

    public static async Task<Product?> GetProductByIdAsync(string connectionString, int id)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return await connection.QuerySingleOrDefaultAsync<Product>(Sql.ProductById, new { Id = id });
    }

    public static async Task<List<ProductDto>> GetProductsByNameAsync(string connectionString, string name)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var rows = await connection.QueryAsync<ProductDto>(Sql.ProductsByName, new { Name = ProductName(name) });
        return rows.AsList();
    }

    public static async Task<List<ProductDto>> GetProductsByIdsAsync(string connectionString, int[] ids)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var rows = await connection.QueryAsync<ProductDto>(Sql.ProductsByIds, new { Ids = ids });
        return rows.AsList();
    }

    public static async Task<List<ProductDto>> GetProductDtosUpToIdAsync(string connectionString, int maxId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var rows = await connection.QueryAsync<ProductDto>(Sql.ProductsUpToId, new { MaxId = maxId });
        return rows.AsList();
    }

    public static async Task<List<Product>> GetProductsUpToIdAsync(string connectionString, int maxId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var rows = await connection.QueryAsync<Product>(Sql.ProductsUpToId, new { MaxId = maxId });
        return rows.AsList();
    }

    /// <summary>One JOIN, multi-mapping and dictionary deduplication of the repeated order rows.</summary>
    public static async Task<List<OrderDto>> GetOrdersWithItemsAsync(string connectionString, int maxOrderId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var byId = new Dictionary<int, OrderDto>();
        var orders = new List<OrderDto>();

        await connection.QueryAsync<OrderHeader, OrderItemDto?, OrderHeader>(
            Sql.OrdersWithItems,
            (header, item) =>
            {
                if (!byId.TryGetValue(header.Id, out var order))
                {
                    order = new OrderDto(header.Id, header.CustomerId, header.CreatedAt, header.Status, []);
                    byId.Add(header.Id, order);
                    orders.Add(order);
                }

                if (item is not null)
                {
                    order.Items.Add(item);
                }

                return header;
            },
            new { MaxOrderId = maxOrderId },
            splitOn: "Id");

        return orders;
    }

    /// <summary>
    /// Text parameters declare the column type explicitly. An anonymous string would be sent
    /// as nvarchar(4000) instead of the declared nvarchar(100).
    /// </summary>
    private static DbString ProductName(string value) =>
        new() { Value = value, Length = ColumnSizes.ProductName, IsAnsi = false, IsFixedLength = false };
}
