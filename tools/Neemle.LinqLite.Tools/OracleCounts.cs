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

    public static long Records(string countsLine)
    {
        return long.Parse(countsLine.Split(' ')[^1], CultureInfo.InvariantCulture);
    }

    public static long Lines(string path)
    {
        return File.ReadAllBytes(path).LongCount(b => b == (byte)'\n');
    }

    [GeneratedRegex("^[0-9]{1,15}( [0-9]{1,15}){4}$")]
    private static partial Regex CountsLine();
}
