using DapperVsEf.Database;

// Usage:
//   prepare --target bench|tests --profile smoke|standard|large [--reset]
//   verify  --target bench|tests
//   info    --target bench|tests
try
{
    if (args.Length == 0)
    {
        Console.Error.WriteLine("Commands: prepare, verify, info. Options: --target bench|tests, --profile smoke|standard|large, --reset");
        return 64;
    }

    var options = CliOptions.Parse(args);
    var lab = new LabDatabase(options.ConnectionString, SqlScripts.Locate());

    return options.Command switch
    {
        "prepare" => await lab.PrepareAsync(options.Profile ?? throw new ArgumentException("prepare requires --profile."), options.Reset),
        "verify" => await lab.VerifyAsync(),
        "info" => await lab.InfoAsync(),
        _ => throw new ArgumentException($"Unknown command '{options.Command}'."),
    };
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"error: {ex.Message}");
    return 64;
}
