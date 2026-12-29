using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class SarifLines
{
    public static IReadOnlyList<string> Sites(IEnumerable<string> lines)
    {
        var sites = new List<string>();
        var (rule, file) = ("", "");
        foreach (var words in lines.Select(line => line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries)))
        {
            var value = words.Length > 1 ? words[1].Replace("\"", "").Replace(",", "") : "";
            var all = string.Join(' ', words);
            if (all.Contains("\"ruleId\"", StringComparison.Ordinal))
            {
                rule = value;
            }

            if (all.Contains("\"uri\"", StringComparison.Ordinal))
            {
                file = value[(value.LastIndexOf('/') + 1)..];
            }

            if (all.Contains("\"startLine\"", StringComparison.Ordinal))
            {
                sites.Add($"{rule} {file}:{value}");
            }
        }

        return sites;
    }

    public static IReadOnlyList<string> Sites(string path)
    {
        return Sites(File.ReadLines(path));
    }
}
