namespace DapperVsEf.Contracts;

/// <summary>Read contract shared by every product query variant.</summary>
public sealed record ProductDto(int Id, string Name, int CategoryId, decimal Price, int Stock);

/// <summary>Input for product inserts; prepared outside the measured code.</summary>
public sealed record NewProduct(string Name, int CategoryId, decimal Price, int Stock);

public sealed record OrderItemDto(int Id, int OrderId, int ProductId, int Quantity, decimal UnitPrice);

/// <summary>Order with its items, without duplicates and ordered by item ID.</summary>
public sealed record OrderDto(int Id, int CustomerId, DateTime CreatedAt, string Status, List<OrderItemDto> Items);

/// <summary>Declared column sizes; SQL parameters must match them to avoid implicit conversions.</summary>
public static class ColumnSizes
{
    public const int ProductName = 100;
    public const int CustomerName = 100;
    public const int CustomerEmail = 200;
    public const int OrderStatus = 20;
    public const byte MoneyPrecision = 18;
    public const byte MoneyScale = 2;
}
