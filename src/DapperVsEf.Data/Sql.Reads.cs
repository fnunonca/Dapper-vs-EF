namespace DapperVsEf.Data;

public static partial class Sql
{
    public const string ProductsByName =
        "SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Name = @Name ORDER BY Id";

    /// <summary>Dapper expands @Ids into one scalar parameter per value.</summary>
    public const string ProductsByIds =
        "SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id IN @Ids ORDER BY Id";

    public const string ProductsUpToId =
        "SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id <= @MaxId ORDER BY Id";

    /// <summary>LEFT JOIN keeps orders without items, the same contract as EF Include.</summary>
    public const string OrdersWithItems =
        "SELECT o.Id, o.CustomerId, o.CreatedAt, o.Status, i.Id, i.OrderId, i.ProductId, i.Quantity, i.UnitPrice " +
        "FROM dbo.Orders AS o LEFT JOIN dbo.OrderItems AS i ON i.OrderId = o.Id " +
        "WHERE o.Id <= @MaxOrderId ORDER BY o.Id, i.Id";
}
