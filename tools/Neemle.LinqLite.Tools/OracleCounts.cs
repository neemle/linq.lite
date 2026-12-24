using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal static partial class OracleCounts
{
    public static string LastLine(string text)
    {
        var line = text.Split('\n').Select(l => l.Trim()).LastOrDefault(l => l.Length > 0) ?? "";
        return CountsLine().IsMatch(line)
            ? line
            : throw new ToolFailure("the generator output does not end with the line of five counts");
    }

    public static long[] Values(string countsLine)
    {
        return countsLine.Split(' ').Select(v => long.Parse(v, CultureInfo.InvariantCulture)).ToArray();
    }

    public static long Records(string countsLine)
    {
        return Values(countsLine)[^1];
    }

    public static long Lines(string path)
    {
        var text = File.ReadAllText(path);
        var terminated = text.LongCount(c => c == '\n');
        return text.Length > 0 && text[^1] != '\n' ? terminated + 1 : terminated;
    }

    [GeneratedRegex("^[0-9]{1,15}( [0-9]{1,15}){4}$")]
    private static partial Regex CountsLine();
}
