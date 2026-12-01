using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Csv;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;

namespace DapperVsEf.Benchmarks;

public abstract class LabConfig : ManualConfig
{
    protected LabConfig(Job fullJob)
    {
        // Smoke runs each case once to validate execution; its numbers are not comparable.
        var smoke = string.Equals(Environment.GetEnvironmentVariable("BENCH_MODE"), "smoke", StringComparison.OrdinalIgnoreCase);
        AddJob(smoke ? Job.Dry : fullJob);
        AddDiagnoser(MemoryDiagnoser.Default);
        AddColumn(StatisticColumn.Median);
        AddExporter(MarkdownExporter.GitHub, CsvExporter.Default, JsonExporter.Full);
    }
}

/// <summary>Reads: BenchmarkDotNet calibration with warm JIT, EF model and SQL Server caches.</summary>
public sealed class ReadConfig : LabConfig
{
    public ReadConfig() : base(Job.Default)
    {
    }
}

/// <summary>Writes: one invocation per iteration, so the partition is restored before each one.</summary>
public sealed class WriteConfig : LabConfig
{
    public WriteConfig() : base(Job.Default.WithInvocationCount(1).WithUnrollFactor(1))
    {
    }
}
