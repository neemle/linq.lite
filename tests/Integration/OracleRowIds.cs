using System.Text.RegularExpressions;

namespace LinqLite.Integration.Tests;

internal static partial class OracleRowIds
{
    public static IEnumerable<string> In(IEnumerable<string> text) => text.SelectMany(chunk => In(chunk));

    public static IEnumerable<string> In(string source) =>
        Written().Matches(source).Select(row => row.Groups[1].Value + "." + row.Groups[2].Value);

    [GeneratedRegex("Trace\\.Row\\(\"([^\"]+)\", \"([^\"]+)\"")]
    private static partial Regex Written();
}
