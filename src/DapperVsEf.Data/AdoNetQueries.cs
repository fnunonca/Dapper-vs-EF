using System.Data;
using DapperVsEf.Contracts;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Data;

/// <summary>
/// Hand-written floor: SqlCommand with typed parameters and SqlDataReader read by ordinal.
/// Estimates the cost of the round trip plus the minimum read, to separate it from ORM overhead.
/// </summary>
public static class AdoNetQueries
{
    public static async Task<ProductDto?> GetProductDtoByIdAsync(string connectionString, int id)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(Sql.ProductById, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleResult);
        ProductDto? result = null;
        while (await reader.ReadAsync())
        {
            if (result is not null)
            {
                throw new InvalidOperationException("Sequence contains more than one element.");
            }

            result = ReadProduct(reader);
        }

        return result;
    }

    public static async Task<List<ProductDto>> GetProductPageAsync(string connectionString, int categoryId, int offset, int pageSize)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(Sql.ProductPage, connection);
        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
        command.Parameters.Add("@Offset", SqlDbType.Int).Value = offset;
        command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleResult);
        var result = new List<ProductDto>(pageSize);
        while (await reader.ReadAsync())
        {
            result.Add(ReadProduct(reader));
        }

        return result;
    }

    private static ProductDto ReadProduct(SqlDataReader reader) =>
        new(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2), reader.GetDecimal(3), reader.GetInt32(4));
}
