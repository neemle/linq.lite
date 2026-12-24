using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class AllocTable
{
    private const string Control = "varying-capture-where-select-sum";

    public static string Markdown(
        string channel, IReadOnlyList<AllocRow> rows, IEnumerable<VerifiedBinary> binaries, List<string> context)
    {
        var bytes = binaries.Where(b => b.Label.EndsWith("-aot", System.StringComparison.Ordinal)).Select(b => b.Bytes);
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

    public static IEnumerable<string> Failures(IReadOnlyList<AllocRow> rows)
    {
        foreach (var row in rows)
        {
            if (row.Gate == "zero" && (row.OnJit > 0 || row.OnAot > 0))
            {
                yield return $"FAIL zero-allocation scenario allocates: {row}";
            }

            if (row.Gate == "nomore" && (row.OnJit > row.OffJit || row.OnAot > row.OffAot))
            {
                yield return $"FAIL more bytes with the generator on than off: {row}";
            }

            if (row.Name == Control && (row.OffJit <= 0 || row.OnJit <= 0 || row.OffAot <= 0 || row.OnAot <= 0))
            {
                yield return $"FAIL positive control: the varying-capture scenario reported no allocation in a run: {row}";
            }
        }

        if (rows.All(row => row.Name != Control))
        {
            yield return "FAIL positive control: the varying-capture scenario was not measured";
        }
    }
}
