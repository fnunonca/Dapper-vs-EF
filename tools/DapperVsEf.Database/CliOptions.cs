using DapperVsEf.Contracts;
using Microsoft.Data.SqlClient;

namespace DapperVsEf.Database;

internal sealed record CliOptions(string Command, string ConnectionString, SeedProfile? Profile, bool Reset)
{
    // Each target is bound to one environment variable and one database name, so a wrong
    // connection string can never point the tool at a database outside the lab.
    private static readonly Dictionary<string, (string EnvVar, string Database)> Targets = new()
    {
        ["bench"] = ("BENCHMARK_CONNECTION_STRING", "DapperVsEfBench"),
        ["tests"] = ("TEST_CONNECTION_STRING", "DapperVsEfTests"),
    };

    public static CliOptions Parse(string[] args)
    {
        string? target = null, profile = null;
        var reset = false;

        for (var i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--target": target = Next(args, ref i); break;
                case "--profile": profile = Next(args, ref i); break;
                case "--reset": reset = true; break;
                default: throw new ArgumentException($"Unknown option '{args[i]}'.");
            }
        }

        if (target is null || !Targets.TryGetValue(target, out var binding))
        {
            throw new ArgumentException("--target must be bench or tests.");
        }

        var connectionString = Environment.GetEnvironmentVariable(binding.EnvVar);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException($"Environment variable {binding.EnvVar} is not set.");
        }

        var database = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        if (!string.Equals(database, binding.Database, StringComparison.Ordinal))
        {
            throw new ArgumentException($"Target '{target}' only works on database {binding.Database}; {binding.EnvVar} points to '{database}'.");
        }

        return new CliOptions(args[0], connectionString, profile is null ? null : SeedProfile.Parse(profile), reset);
    }

    private static string Next(string[] args, ref int i) =>
        ++i < args.Length ? args[i] : throw new ArgumentException($"Option '{args[i - 1]}' needs a value.");
}
