using BenchmarkDotNet.Running;

// Usage: dotnet run -c Release -- --filter '*ProductByIdDto*'
// BENCH_MODE=smoke runs every case once (validates execution only; not for conclusions).
var summaries = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args).ToList();

// A functional failure must stop the pipeline instead of producing a partial report.
var failed = summaries.Count == 0
    || summaries.Any(s => s.HasCriticalValidationErrors || s.Reports.Any(r => !r.Success));
return failed ? 1 : 0;
