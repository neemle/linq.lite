using System.Text.RegularExpressions;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

internal sealed partial record OracleGeneratorRun(int Code, string Printed, string Source, string Recorded)
{
    public string CountsLine => Printed.Split('\n', StringSplitOptions.RemoveEmptyEntries)[^1].TrimEnd('\r');

    public static OracleGeneratorRun With(params string[] options)
    {
        var directory = Directory.CreateTempSubdirectory("oracle-shard-").FullName;
        try
        {
            var path = Path.Join(directory, "OracleProgram.cs");
            var ids = Path.Join(directory, "ids.txt");
            using var printed = new StringWriter();
            var code = Cli.Run([path, "--ids", ids, .. options], printed);
            return new OracleGeneratorRun(code, printed.ToString(), Read(path), Read(ids));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static string Read(string path)
    {
        return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
    }

    public static OracleGeneratorRun Shard(int index, int count)
    {
        return With("--shard", $"{index}/{count}");
    }

    public static IReadOnlyList<string> Ids(string source, IReadOnlySet<string> known)
    {
        return Quoted().Matches(source).Select(m => m.Groups[1].Value).Concat(OracleRowIds.In(source))
            .Where(known.Contains).Distinct().ToList();
    }

    [GeneratedRegex("\"([A-Za-z0-9_.>\\[\\]()=,-]+)\"")]
    private static partial Regex Quoted();
}
