using System.Text.RegularExpressions;
using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

internal sealed partial record OracleGeneratorRun(
    int Code, string Printed, IEnumerable<string> Source, IEnumerable<string> Recorded)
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
            return new OracleGeneratorRun(code, printed.ToString(), Written(path, code), Written(ids, code));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    // Only a refused run may leave a file unwritten: a run that succeeded must have written it, or the read throws.
    private static IEnumerable<string> Written(string path, int code) =>
        code != 0 && !File.Exists(path) ? [] : OracleText.Read(path);

    // The ids of a file of ids, one to a line.
    public static IEnumerable<string> Lines(IEnumerable<string> pieces) =>
        pieces.SelectMany(piece => piece.Split('\n', StringSplitOptions.RemoveEmptyEntries));

    public static OracleGeneratorRun Shard(int index, int count)
    {
        return With("--shard", $"{index}/{count}");
    }

    // The quoted ids of the whole text first, then the ids of its rows, in one reading of the pieces.
    public static IReadOnlyList<string> Ids(IEnumerable<string> source, IReadOnlySet<string> known)
    {
        var quoted = new List<string>();
        var rows = new List<string>();
        foreach (var chunk in source)
        {
            quoted.AddRange(Quoted().Matches(chunk).Select(m => m.Groups[1].Value).Where(known.Contains));
            rows.AddRange(OracleRowIds.In(chunk).Where(known.Contains));
        }

        return quoted.Concat(rows).Distinct().ToList();
    }

    [GeneratedRegex("\"([A-Za-z0-9_.>\\[\\]()=,-]+)\"")]
    private static partial Regex Quoted();
}
