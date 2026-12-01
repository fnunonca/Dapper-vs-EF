namespace DapperVsEf.Contracts;

public sealed record SeedProfile(string Name, int Customers, int Products, int Orders)
{
    public int OrderItems => Orders * SeedData.ItemsPerOrder;

    public static readonly SeedProfile Smoke = new("smoke", 100, 1_000, 1_000);
    public static readonly SeedProfile Standard = new("standard", 10_000, 100_000, 100_000);
    public static readonly SeedProfile Large = new("large", 100_000, 1_000_000, 1_000_000);

    public static SeedProfile Parse(string name) => name.ToLowerInvariant() switch
    {
        "smoke" => Smoke,
        "standard" => Standard,
        "large" => Large,
        _ => throw new ArgumentException($"Unknown profile '{name}'. Use smoke, standard or large."),
    };
}

/// <summary>
/// Deterministic dataset: every value is a pure function of the fixed seed and the row ID,
/// so the seed tool and the tests derive the same expected rows.
/// Distribution: 20 product categories assigned round-robin; prices uniform in 1.00..999.99;
/// stock uniform in 0..999; order status 60% Paid, 20% Shipped, 15% Pending, 5% Cancelled;
/// customers and products of orders uniform; 5 items per order; dates within the year before
/// the reference date.
/// </summary>
public static class SeedData
{
    public const int Seed = 42;
    public const int CategoryCount = 20;
    public const int ItemsPerOrder = 5;
    public const int UnicodeProductId = 7;
    public const int MaxLengthProductId = 11;

    public static readonly DateTime ReferenceDate = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

    private const int PriceStream = 1, StockStream = 2, OrderCustomerStream = 3, OrderDateStream = 4,
        OrderStatusStream = 5, ItemProductStream = 6, ItemQuantityStream = 7;

    public static string CustomerName(int id) => $"Customer {id:D7}";

    public static string CustomerEmail(int id) => $"customer{id}@example.test";

    public static string ProductName(int id) => id switch
    {
        UnicodeProductId => $"Café Ñandú 東京 {id:D7}",
        MaxLengthProductId => new string('X', ColumnSizes.ProductName - 8) + $" {id:D7}",
        _ => $"Product {id:D7}",
    };

    public static int ProductCategoryId(int id) => 1 + (id - 1) % CategoryCount;

    public static decimal ProductPrice(int id) => (100 + (int)(Mix(PriceStream, id) % 99_900)) / 100m;

    public static int ProductStock(int id) => (int)(Mix(StockStream, id) % 1_000);

    public static ProductDto Product(int id) =>
        new(id, ProductName(id), ProductCategoryId(id), ProductPrice(id), ProductStock(id));

    public static int OrderCustomerId(int id, SeedProfile profile) =>
        1 + (int)(Mix(OrderCustomerStream, id) % (ulong)profile.Customers);

    public static DateTime OrderCreatedAt(int id) =>
        ReferenceDate.AddMinutes(-(int)(Mix(OrderDateStream, id) % 525_600));

    public static string OrderStatus(int id) => (Mix(OrderStatusStream, id) % 100) switch
    {
        < 60 => "Paid",
        < 80 => "Shipped",
        < 95 => "Pending",
        _ => "Cancelled",
    };

    public static int ItemOrderId(int id) => 1 + (id - 1) / ItemsPerOrder;

    public static int ItemProductId(int id, SeedProfile profile) =>
        1 + (int)(Mix(ItemProductStream, id) % (ulong)profile.Products);

    public static int ItemQuantity(int id) => 1 + (int)(Mix(ItemQuantityStream, id) % 5);

    public static OrderItemDto OrderItem(int id, SeedProfile profile)
    {
        var productId = ItemProductId(id, profile);
        return new OrderItemDto(id, ItemOrderId(id), productId, ItemQuantity(id), ProductPrice(productId));
    }

    // SplitMix64 finalizer over (seed, stream, id).
    private static ulong Mix(int stream, long id)
    {
        unchecked
        {
            var z = (ulong)Seed * 0x9E3779B97F4A7C15UL + (ulong)stream * 0xBF58476D1CE4E5B9UL + (ulong)id;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}

/// <summary>
/// Reserved rows of dbo.Products that write benchmarks may change. Mirrors the layout inside
/// the dbo.RestoreWritePartition procedure (sql/004-procedures.sql); keep both in sync.
/// </summary>
public static class WritePartition
{
    public const int UpdateSet100Category = 9100;
    public const int UpdateSet1000Category = 9101;
    public const int DeleteSet100Category = 9200;
    public const int DeleteSet1000Category = 9201;
    public const int UpdateSingleCategory = 9300;
    public const int InsertSingleCategory = 9400;
    public const int InsertBatchCategory = 9401;

    public const int UpdateSingleProductId = 1_000_500_001;
    public const int TotalRows = 100 + 1_000 + 100 + 1_000 + 1;
    public const int InitialStock = 100;

    public static int UpdateSetCategory(int rows) => rows == 100 ? UpdateSet100Category : UpdateSet1000Category;

    public static int DeleteSetCategory(int rows) => rows == 100 ? DeleteSet100Category : DeleteSet1000Category;

    /// <summary>Initial price of the N-th (zero-based) row of a reserved category.</summary>
    public static decimal InitialPrice(int n) => 10 + n % 100;
}
