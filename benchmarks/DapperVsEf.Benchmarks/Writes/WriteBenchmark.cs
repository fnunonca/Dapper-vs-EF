using System.Data;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Benchmarks.Writes;

/// <summary>
/// Writes run one invocation per iteration. Before each iteration the reserved category is
/// restored to its known initial state; after it, the effect is validated outside the timer.
/// GlobalCleanup restores it again so later runs start from the prepared dataset.
/// </summary>
public abstract class WriteBenchmark : DbBenchmark
{
    protected void Restore(int categoryId)
    {
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();
        using var command = new SqlCommand("dbo.RestoreWritePartition", connection) { CommandType = CommandType.StoredProcedure };
        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
        command.ExecuteNonQuery();
    }

    /// <summary>Row count and price total of a reserved category.</summary>
    protected (int Rows, decimal PriceTotal) Observe(int categoryId)
    {
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();
        using var command = new SqlCommand(
            "SELECT COUNT(*), COALESCE(SUM(Price), 0) FROM dbo.Products WHERE CategoryId = @CategoryId", connection);
        command.Parameters.Add("@CategoryId", SqlDbType.Int).Value = categoryId;
        using var reader = command.ExecuteReader();
        reader.Read();
        return (reader.GetInt32(0), reader.GetDecimal(1));
    }

    protected static void Expect(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException("Write benchmark produced an unexpected state: " + message);
        }
    }
}
