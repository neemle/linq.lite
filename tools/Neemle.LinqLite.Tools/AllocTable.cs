using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class AllocTable
{
    public const string Control = "varying-capture-where-select-sum";

    public static string Markdown(
        string channel, IReadOnlyList<AllocRow> rows, IEnumerable<VerifiedBinary> binaries, List<string> context)
    {
        var bytes = binaries.Where(b => b.Label.EndsWith("-aot", StringComparison.Ordinal)).Select(b => b.Bytes);
        List<string> lines =
        [
            $"### {channel}: bytes per call (JIT untiered, static NativeAOT size-optimised, concurrent GC off)",
            "",
            "| scenario | gate | off JIT | on JIT | off NativeAOT | on NativeAOT |",
            "|---|---|---|---|---|---|",
            .. rows.Select(row => $"| {row.ToString().Replace(" ", " | ")} |"),
            "",
            $"NativeAOT binary bytes off/on: {string.Join('/', bytes)}",
            "",
            "<details><summary>GC mode of each run, and a context line (counters only) for each scenario "
                + "whose worst call allocated</summary>",
            "",
            "```",
            .. context,
            "```",
            "",
            "</details>",
        ];
        return string.Join('\n', lines) + "\n";
    }

    public static string NotStrictlyBetter(string channel, IEnumerable<AllocRow> rows, string? architecture)
    {
        var jit = NotBetter.Platform("JIT", architecture);
        var aot = NotBetter.Platform("NativeAOT", architecture);
        var pairs = rows.SelectMany(row => new ShapePair[]
        {
            new(row.Name, jit, row.OffJit, row.OnJit, 1),
            new(row.Name, aot, row.OffAot, row.OnAot, 1),
        });
        return NotBetter.Bytes(channel, pairs);
    }

    public static IEnumerable<string> Failures(IReadOnlyList<AllocRow> rows)
    {
        var missing = rows.All(row => row.Name != Control)
            ? ["FAIL positive control: the varying-capture scenario was not measured"]
            : Array.Empty<string>();
        return rows.SelectMany(Broken).Concat(missing);
    }

    private static IEnumerable<string> Broken(AllocRow row)
    {
        if (Allocates(row))
        {
            yield return $"FAIL zero-allocation scenario allocates: {row}";
        }

        if (Grows(row))
        {
            yield return $"FAIL more bytes with the generator on than off: {row}";
        }

        if (row.Name == Control && Silent(row))
        {
            yield return "FAIL positive control: the varying-capture scenario reported no allocation in a run: "
                + row;
        }
    }

    private static bool Allocates(AllocRow row)
    {
        return row.Gate == "zero" && (row.OnJit > 0 || row.OnAot > 0);
    }

    private static bool Grows(AllocRow row)
    {
        return row.Gate == "nomore" && (row.OnJit > row.OffJit || row.OnAot > row.OffAot);
    }

    private static bool Silent(AllocRow row)
    {
        return new[] { row.OffJit, row.OnJit, row.OffAot, row.OnAot }.Any(bytes => bytes <= 0);
    }
}
