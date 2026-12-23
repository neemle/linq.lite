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
        var bytes = File.ReadAllBytes(path);
        var terminated = bytes.LongCount(b => b == (byte)'\n');
        return bytes.Length > 0 && bytes[^1] != (byte)'\n' ? terminated + 1 : terminated;
    }

    [GeneratedRegex("^[0-9]{1,15}( [0-9]{1,15}){4}$")]
    private static partial Regex CountsLine();
}
