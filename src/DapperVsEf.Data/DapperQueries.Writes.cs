using System.Data;
using Dapper;
using DapperVsEf.Contracts;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Data;

public static partial class DapperQueries
{
    public const string ProductTableType = "dbo.ProductInsertType";

    /// <summary>One INSERT in autocommit; returns the generated ID.</summary>
    public static async Task<int> InsertProductAsync(string connectionString, NewProduct product)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return await connection.ExecuteScalarAsync<int>(Sql.InsertProduct, InsertParameters(product));
    }

    /// <summary>
    /// Sequential strategy: Dapper runs the INSERT once per element, N round trips for N rows,
    /// inside one explicit transaction. This is not a bulk insert.
    /// </summary>
    public static async Task<int> InsertProductsLoopAsync(string connectionString, IReadOnlyList<NewProduct> products)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var parameters = new List<DynamicParameters>(products.Count);
        foreach (var product in products)
        {
            parameters.Add(InsertParameters(product));
        }

        var inserted = await connection.ExecuteAsync(Sql.InsertProductRow, parameters, transaction);
        await transaction.CommitAsync();
        return inserted;
    }

    /// <summary>Single-send strategy: one table-valued parameter and one INSERT ... SELECT.</summary>
    public static async Task<int> InsertProductsTvpAsync(string connectionString, IReadOnlyList<NewProduct> products)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        using var rows = new DataTable();
        rows.Columns.Add("Name", typeof(string)).MaxLength = ColumnSizes.ProductName;
        rows.Columns.Add("CategoryId", typeof(int));
        rows.Columns.Add("Price", typeof(decimal));
        rows.Columns.Add("Stock", typeof(int));
        foreach (var product in products)
        {
            rows.Rows.Add(product.Name, product.CategoryId, product.Price, product.Stock);
        }

        var inserted = await connection.ExecuteScalarAsync<int>(
            Sql.InsertProductsTvp, new { Rows = rows.AsTableValuedParameter(ProductTableType) }, transaction);
        await transaction.CommitAsync();
        return inserted;
    }

    /// <summary>SELECT then UPDATE, both in autocommit; returns the affected rows.</summary>
    public static async Task<int> UpdateProductPriceAsync(string connectionString, int id, decimal delta)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var product = await connection.QuerySingleAsync<Product>(Sql.ProductById, new { Id = id });
        product.Price += delta;

        var parameters = new DynamicParameters();
        parameters.Add("Price", product.Price, DbType.Decimal, precision: ColumnSizes.MoneyPrecision, scale: ColumnSizes.MoneyScale);
        parameters.Add("Id", product.Id, DbType.Int32);
        return await connection.ExecuteAsync(Sql.UpdateProductPrice, parameters);
    }

    public static async Task<int> UpdatePricesByCategoryAsync(string connectionString, int categoryId, decimal delta)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var parameters = new DynamicParameters();
        parameters.Add("Delta", delta, DbType.Decimal, precision: ColumnSizes.MoneyPrecision, scale: ColumnSizes.MoneyScale);
        parameters.Add("CategoryId", categoryId, DbType.Int32);
        return await connection.ExecuteAsync(Sql.UpdatePricesByCategory, parameters);
    }

    public static async Task<int> DeleteProductsByCategoryAsync(string connectionString, int categoryId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return await connection.ExecuteAsync(Sql.DeleteProductsByCategory, new { CategoryId = categoryId });
    }

    /// <summary>
    /// Explicit type, length, precision and scale. Without them SqlClient derives the decimal
    /// precision from each value, which changes the parameter declaration between rows.
    /// </summary>
    private static DynamicParameters InsertParameters(NewProduct product)
    {
        var parameters = new DynamicParameters();
        parameters.Add("Name", ProductName(product.Name));
        parameters.Add("CategoryId", product.CategoryId, DbType.Int32);
        parameters.Add("Price", product.Price, DbType.Decimal, precision: ColumnSizes.MoneyPrecision, scale: ColumnSizes.MoneyScale);
        parameters.Add("Stock", product.Stock, DbType.Int32);
        return parameters;
    }
}
