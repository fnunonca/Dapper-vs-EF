using Dapper;
using DapperVsEf.Contracts;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Data;

/// <summary>
/// Dapper variants. Every method opens and disposes its own pooled connection, so the
/// measured boundary matches the EF variants, which create and dispose a context per call.
/// </summary>
public static partial class DapperQueries
{
    public static async Task<ProductDto?> GetProductDtoByIdAsync(string connectionString, int id)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return await connection.QuerySingleOrDefaultAsync<ProductDto>(Sql.ProductById, new { Id = id });
    }

    public static async Task<List<ProductDto>> GetProductPageAsync(string connectionString, int categoryId, int offset, int pageSize)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var rows = await connection.QueryAsync<ProductDto>(
            Sql.ProductPage, new { CategoryId = categoryId, Offset = offset, PageSize = pageSize });
        return rows.AsList();
    }
}
