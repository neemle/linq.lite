using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ExpectedNames
{
    public static IReadOnlyList<string> Read(string root)
    {
        return FromLines(File.ReadAllLines(Path.Combine(root, "samples", "Demo", "expected.txt")));
    }

    public static IReadOnlyList<string> FromLines(IEnumerable<string> lines)
    {
        var names = new List<string>();
        foreach (var line in lines)
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon <= 0)
            {
                throw new ToolFailure($"a line of expected.txt has no scenario name before a colon: {line}");
            }

            names.Add(line[..colon]);
        }

        var groups = names.GroupBy(n => n, StringComparer.Ordinal);
        var repeated = groups.Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        return repeated.Count == 0 ? names : throw new ToolFailure($"names repeat: {string.Join(", ", repeated)}");
    }
}
