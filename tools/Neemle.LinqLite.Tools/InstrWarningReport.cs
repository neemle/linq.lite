using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// What an instruction comparison that only warns prints: one warning per row above, and the counts.
internal static class InstrWarningReport
{
    private static readonly (string Runtime, string Off, string On)[] Runtimes =
    [
        ("JIT", InstrBinaries.OffJit, InstrBinaries.OnJit),
        ("NativeAOT", InstrBinaries.OffAot, InstrBinaries.OnAot),
    ];

    public static string Listed(IReadOnlyList<ScenarioMeasure> rows, long calls, ToolContext tool, string? architecture)
    {
        var found = Found(rows, architecture).ToList();
        if (found.Count == 0)
        {
            return "";
        }

        var above = found.Where(pair => pair.On > pair.Off).ToList();
        above.ForEach(pair => tool.Output.WriteLine(Warning(pair)));
        List<string> lines =
        [
            "",
            $"#### Instruction warnings, {architecture}",
            "",
            $"These rows fail no run: {InstrWarnings.Reason}.",
            "",
            $"Above System.Linq, warned: {above.Count}. No longer above, can leave the list: "
                + $"{found.Count - above.Count}.",
            "",
            "| scenario | platform | off | on | state |",
            "|---|---|---|---|---|",
            .. found.Select(pair => Row(pair, calls)),
        ];
        return string.Join('\n', lines) + "\n";
    }

    public static string Compact(IReadOnlyList<ScenarioMeasure> rows, ToolContext tool)
    {
        var platform = NotBetter.Platform("NativeAOT", tool.Variable("RUNNER_ARCH"));
        var above = rows.Where(NativeAotRule.Worse).ToList();
        foreach (var row in above)
        {
            var off = row.NetOf(InstrBinaries.OffAot);
            var on = row.NetOf(InstrBinaries.OnAot);
            tool.Output.WriteLine(Warning(new ShapePair(row.Name, platform, off, on, 1)));
        }

        return $"\nInstruction warnings: {above.Count} of {rows.Count} rows above off. "
            + "More instructions warn and fail no run here; more bytes still fail.\n";
    }

    private static IEnumerable<ShapePair> Found(IReadOnlyList<ScenarioMeasure> rows, string? architecture)
    {
        return Runtimes.SelectMany(runtime =>
        {
            var platform = NotBetter.Platform(runtime.Runtime, architecture);
            return rows.Where(row => InstrWarnings.Excuses(row.Name, platform)).Select(
                row => new ShapePair(row.Name, platform, row.NetOf(runtime.Off), row.NetOf(runtime.On), 1));
        });
    }

    private static string Warning(ShapePair pair)
    {
        return $"::warning title=Instruction warning {pair.Platform}::{pair.Name} executes more instructions with "
            + $"the generator on than off: net Ir {pair.Off} off, {pair.On} on";
    }

    private static string Row(ShapePair pair, long calls)
    {
        var state = pair.On > pair.Off ? "above, warning" : "not above, can leave the list";
        var off = FixedFormat.Format(pair.Off / (double)calls, 1);
        var on = FixedFormat.Format(pair.On / (double)calls, 1);
        return $"| {pair.Name} | {pair.Platform} | {off} | {on} | {state} |";
    }
}
