using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Equal figures prove nothing where System.Linq runs on both sides: every row says which code called its lambda.
internal static class StackPaths
{
    private const string Generated = "generated";

    private const string Linq = "linq";

    public static IReadOnlyList<string> Names(string off, string on)
    {
        var names = Of("off", off, Linq);
        return names.SequenceEqual(Of("on", on, Generated))
            ? names
            : throw new ToolFailure("the two binaries hold different rows");
    }

    private static List<string> Of(string label, string output, string wanted)
    {
        var rows = output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Split(' '))
            .ToList();
        var others = rows.Where(row => row.Length != 2 || row[1] != wanted)
            .Select(row => string.Join(' ', row).Safe())
            .ToList();
        if (rows.Count == 0 || others.Count > 0)
        {
            throw new ToolFailure($"generator {label}: {rows.Count} rows, not {wanted}: {string.Join(", ", others)}");
        }

        return rows.Select(row => row[0]).ToList();
    }
}
