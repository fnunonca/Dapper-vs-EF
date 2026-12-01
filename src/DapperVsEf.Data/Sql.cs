namespace DapperVsEf.Data;

/// <summary>SQL shared by the ADO.NET, Dapper and SqlQuery variants, so they send identical text.</summary>
public static partial class Sql
{
    public const string ProductById =
        "SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE Id = @Id";

    public const string ProductPage =
        "SELECT Id, Name, CategoryId, Price, Stock FROM dbo.Products WHERE CategoryId = @CategoryId " +
        "ORDER BY Id OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
}
