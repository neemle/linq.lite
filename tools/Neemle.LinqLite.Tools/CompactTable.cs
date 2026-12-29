using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class CompactTable
{
    public static string Markdown(string channel, IEnumerable<CompactRow> rows)
    {
        List<string> lines =
        [
            $"### {channel}: compact System.Linq, static NativeAOT, bytes per call",
            "",
            "| scenario | off | gate | on |",
            "|---|---|---|---|",
            .. rows.Select(row => $"| {row.ToString().Replace(" ", " | ")} |"),
        ];
        return string.Join('\n', lines) + "\n";
    }

    public static string NotStrictlyBetter(string channel, IEnumerable<CompactRow> rows, string? architecture)
    {
        var platform = NotBetter.Platform("NativeAOT", architecture);
        var pairs = rows.Select(row => new ShapePair(row.Name, platform, row.Off, row.On, 1));
        return NotBetter.Bytes($"{channel}, compact System.Linq", pairs);
    }

    public static IEnumerable<string> Failures(IReadOnlyList<CompactRow> rows)
    {
        var missing = rows.All(row => row.Name != AllocTable.Control)
            ? ["FAIL positive control: the varying-capture scenario was not measured"]
            : Array.Empty<string>();
        var fewer = rows.Any(row => row.On < row.Off)
            ? Array.Empty<string>()
            : ["FAIL positive control: no scenario takes fewer bytes with the generator on than off"];
        return rows.SelectMany(Broken).Concat(missing).Concat(fewer);
    }

    private static IEnumerable<string> Broken(CompactRow row)
    {
        if (row.Gate != "info" && row.On > row.Off)
        {
            yield return $"FAIL more bytes with the generator on than off: {row}";
        }

        if (row.Name == AllocTable.Control && (row.Off <= 0 || row.On <= 0))
        {
            yield return "FAIL positive control: the varying-capture scenario reported no allocation in a run: "
                + row;
        }
    }
}
