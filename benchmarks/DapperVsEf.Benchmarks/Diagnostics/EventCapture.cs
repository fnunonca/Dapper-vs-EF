using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Benchmarks.Diagnostics;

/// <summary>One request or transaction event observed by SQL Server for a tagged connection.</summary>
internal sealed record CapturedEvent(string Tag, string Name, long Sequence, string Text, string? TransactionState, string? TransactionType, XElement? Plan);

/// <summary>
/// Server-side capture with an Extended Events session. It records what SQL Server actually
/// received (text, parameter declarations, transaction requests), independently of the ORM,
/// by filtering on the connection's Application Name.
/// </summary>
internal sealed partial class EventCapture(string connectionString)
{
    private const string Session = "DapperVsEfDiag";
    private const string FilePattern = "/var/opt/mssql/log/DapperVsEfDiag*.xel";

    /// <summary>Unique per process, so events of earlier diagnostic runs are ignored.</summary>
    public string Prefix { get; } = $"DvE-diag-{Guid.NewGuid():N}"[..17];

    /// <summary>Connection string whose requests are captured under the given tag.</summary>
    public string Tagged(string tag) =>
        new SqlConnectionStringBuilder(connectionString) { ApplicationName = $"{Prefix}:{tag}" }.ConnectionString;

    public async Task StartAsync(bool withPlans)
    {
        var filter = $"WHERE (sqlserver.like_i_sql_unicode_string(sqlserver.client_app_name, N'{Prefix}%'))";
        var actions = "ACTION (sqlserver.client_app_name, package0.event_sequence)";
        var plans = withPlans ? $", ADD EVENT sqlserver.query_post_execution_showplan ({actions} {filter})" : "";

        await ExecuteAsync($"""
            IF EXISTS (SELECT 1 FROM sys.server_event_sessions WHERE name = N'{Session}')
                DROP EVENT SESSION {Session} ON SERVER;
            CREATE EVENT SESSION {Session} ON SERVER
                ADD EVENT sqlserver.rpc_completed ({actions} {filter}),
                ADD EVENT sqlserver.sql_batch_completed ({actions} {filter}),
                ADD EVENT sqlserver.sql_transaction ({actions} {filter}){plans}
                ADD TARGET package0.event_file (SET filename = N'/var/opt/mssql/log/{Session}.xel', max_file_size = 256)
                WITH (MAX_DISPATCH_LATENCY = 1 SECONDS, EVENT_RETENTION_MODE = NO_EVENT_LOSS);
            ALTER EVENT SESSION {Session} ON SERVER STATE = START;
            """);
    }

    /// <summary>Stops the session (flushing its buffers) and returns this run's events in order.</summary>
    public async Task<List<CapturedEvent>> StopAndReadAsync()
    {
        await ExecuteAsync($"ALTER EVENT SESSION {Session} ON SERVER STATE = STOP;");

        var events = new List<CapturedEvent>();
        await using (var connection = new SqlConnection(connectionString))
        {
            await connection.OpenAsync();
            await using var command = new SqlCommand(
                "SELECT event_data FROM sys.fn_xe_file_target_read_file(@pattern, NULL, NULL, NULL) WHERE event_data LIKE @prefix",
                connection) { CommandTimeout = 300 };
            command.Parameters.AddWithValue("@pattern", FilePattern);
            command.Parameters.AddWithValue("@prefix", $"%{Prefix}:%");

            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (Parse(XElement.Parse(reader.GetString(0))) is { } captured)
                {
                    events.Add(captured);
                }
            }
        }

        await ExecuteAsync($"DROP EVENT SESSION {Session} ON SERVER;");
        events.Sort((a, b) => a.Sequence.CompareTo(b.Sequence));
        return events;
    }

    private CapturedEvent? Parse(XElement element)
    {
        var app = Action(element, "client_app_name");
        if (app is null || !app.StartsWith(Prefix + ":", StringComparison.Ordinal))
        {
            return null;
        }

        var name = (string?)element.Attribute("name") ?? "";
        var text = Data(element, "statement") ?? Data(element, "batch_text") ?? "";
        var plan = element.Elements("data").FirstOrDefault(d => (string?)d.Attribute("name") == "showplan_xml")
            ?.Element("value")?.Elements().FirstOrDefault();

        return new CapturedEvent(
            app[(Prefix.Length + 1)..],
            name,
            long.Parse(Action(element, "event_sequence") ?? "0"),
            text,
            DataText(element, "transaction_state"),
            DataText(element, "transaction_type"),
            plan);
    }

    private static string? Data(XElement e, string name) =>
        e.Elements("data").FirstOrDefault(d => (string?)d.Attribute("name") == name)?.Element("value")?.Value;

    private static string? DataText(XElement e, string name) =>
        e.Elements("data").FirstOrDefault(d => (string?)d.Attribute("name") == name)?.Element("text")?.Value;

    private static string? Action(XElement e, string name) =>
        e.Elements("action").FirstOrDefault(d => (string?)d.Attribute("name") == name)?.Element("value")?.Value;

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

/// <summary>SQL text and parameter declarations of a request, without the parameter values.</summary>
internal sealed partial record StatementShape(string Sql, string Declarations)
{
    public int ParameterCount => ParameterName().Matches(Declarations).Count;

    /// <summary>Splits "exec sp_executesql N'sql',N'declarations',values" into its fixed parts.</summary>
    public static StatementShape From(string statement)
    {
        var match = ExecuteSql().Match(statement);
        if (!match.Success)
        {
            return new StatementShape(statement, "");
        }

        var prefix = statement.StartsWith("declare ", StringComparison.OrdinalIgnoreCase) ? "[table-valued parameter payload] " : "";
        return new StatementShape(prefix + match.Groups[1].Value.Replace("''", "'"), match.Groups[2].Value.Replace("''", "'"));
    }

    [GeneratedRegex(@"exec sp_executesql N'((?:[^']|'')*)'(?:,N'((?:[^']|'')*)')?")]
    private static partial Regex ExecuteSql();

    [GeneratedRegex(@"@\w+ ")]
    private static partial Regex ParameterName();
}
