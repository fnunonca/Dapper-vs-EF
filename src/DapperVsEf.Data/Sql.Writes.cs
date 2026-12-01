namespace DapperVsEf.Data;

public static partial class Sql
{
    public const string InsertProduct =
        "INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) OUTPUT INSERTED.Id " +
        "VALUES (@Name, @CategoryId, @Price, @Stock)";

    public const string InsertProductRow =
        "INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) VALUES (@Name, @CategoryId, @Price, @Stock)";

    /// <summary>One DML command for the whole batch; @Rows is a dbo.ProductInsertType TVP.</summary>
    public const string InsertProductsTvp =
        "INSERT INTO dbo.Products (Name, CategoryId, Price, Stock) " +
        "SELECT Name, CategoryId, Price, Stock FROM @Rows; SELECT @@ROWCOUNT;";

    public const string UpdateProductPrice = "UPDATE dbo.Products SET Price = @Price WHERE Id = @Id";

    public const string UpdatePricesByCategory =
        "UPDATE dbo.Products SET Price = Price + @Delta WHERE CategoryId = @CategoryId";

    public const string DeleteProductsByCategory = "DELETE FROM dbo.Products WHERE CategoryId = @CategoryId";
}
