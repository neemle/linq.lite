using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class StackSummary
{
    private const string Columns =
        "| state | row | off bytes | on bytes | on - off | off depth | on depth |\n|---|---|---|---|---|---|---|\n";

    public static string Build(string label, IReadOnlyList<StackRow> rows)
    {
        var worse = rows.Where(row => row.IsWorse).ToList();
        return $"### Stack, generator on against off: {label}\n\n"
            + "Bytes: from the caller of the chain to its first lambda call. Depth: how many times the call site is "
            + "entered inside itself in 8 MB. Both sides were built and read on this worker.\n\n"
            + $"**Rows that take more stack with the generator on: {worse.Count} of {rows.Count}**\n\n"
            + (worse.Count > 0 ? Table(worse) : string.Empty)
            + $"\n<details><summary>All {rows.Count} rows</summary>\n\n{Table(rows)}\n</details>\n\n";
    }

    private static string Table(IEnumerable<StackRow> rows)
    {
        return Columns + string.Concat(rows.Select(Line));
    }

    private static string Line(StackRow row)
    {
        var (off, on) = (row.Off, row.On);
        return $"| {row.State} | {row.Name} | {off.Gap} | {on.Gap} | {on.Gap - off.Gap} | {off.Depth} | {on.Depth} |\n";
    }
}
