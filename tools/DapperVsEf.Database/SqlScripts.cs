using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DapperVsEf.Database;

/// <summary>The versioned SQL scripts under sql/, the single source of the schema.</summary>
internal sealed partial class SqlScripts
{
    private readonly List<(string Name, string Text)> _scripts;

    private SqlScripts(List<(string, string)> scripts) => _scripts = scripts;

    /// <summary>SHA-256 over every script, used to detect a schema that no longer matches.</summary>
    public string Hash =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Concat(_scripts.Select(s => s.Name + "\n" + s.Text)))));

    public static SqlScripts Locate()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "sql");
            if (File.Exists(Path.Combine(candidate, "001-schema.sql")))
            {
                var scripts = Directory.GetFiles(candidate, "*.sql")
                    .OrderBy(p => p, StringComparer.Ordinal)
                    .Select(p => (Path.GetFileName(p), File.ReadAllText(p).ReplaceLineEndings("\n")))
                    .ToList();
                return new SqlScripts(scripts);
            }
        }

        throw new InvalidOperationException("Could not find the sql/ directory above " + AppContext.BaseDirectory);
    }

    /// <summary>Batches of every script in file order, split on GO lines.</summary>
    public IEnumerable<(string Script, string Batch)> Batches()
    {
        foreach (var (name, text) in _scripts)
        {
            foreach (var batch in GoSeparator().Split(text))
            {
                if (!string.IsNullOrWhiteSpace(batch))
                {
                    yield return (name, batch);
                }
            }
        }
    }

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex GoSeparator();
}
