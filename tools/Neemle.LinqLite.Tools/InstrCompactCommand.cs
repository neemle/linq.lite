using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

// The NativeAOT demo pair built with the compact System.Linq: generator on executes no more instructions than off.
internal sealed class InstrCompactCommand(ToolContext? context = null) : ICommand
{
    public string Name => "instr-compact";

    public int Run(string[] args)
    {
        if (args.Length != 3)
        {
            throw new ToolFailure("usage: instr-compact <sdk> <generator off binary> <generator on binary>");
        }

        var tool = context ?? ToolContext.Process;
        InstrBinary[] binaries =
        [
            new(InstrBinaries.OffAot, [args[1]], null),
            new(InstrBinaries.OnAot, [args[2]], null),
        ];
        var names = ExpectedNames.Read(RepoRoot.Find());
        var calls = InstrCalls.From(tool.Variable("INSTR_CALLS"));
        var plan = new LegPlan(new ShardSpec(0, 1), names, calls);
        var work = Directory.CreateTempSubdirectory("instr-compact-");
        try
        {
            var rows = InstrLegCommand.Scenarios(plan, binaries, Path.Join(work.FullName, "cg"), tool);
            return Gate(args[0], rows, calls, tool);
        }
        finally
        {
            work.Delete(true);
        }
    }

    internal static int Gate(string sdk, IReadOnlyList<ScenarioMeasure> rows, long calls, ToolContext tool)
    {
        var text = new StringBuilder(
            $"### {sdk.Safe()}: compact System.Linq, NativeAOT instructions per call, net, N={calls} calls\n\n"
            + "| scenario | gate | off | on |\n|---|---|---|---|\n");
        foreach (var row in rows)
        {
            var cells = string.Join(" | ", row.Runs.Select(r => FixedFormat.Format(r.Net / (double)calls, 1)));
            text.Append($"| {row.Name} | {row.Mark} | {cells} |\n");
        }

        var platform = NotBetter.Platform("NativeAOT", tool.Variable("RUNNER_ARCH"));
        var pairs = rows.Select(row => new ShapePair(
            row.Name, platform, row.NetOf(InstrBinaries.OffAot), row.NetOf(InstrBinaries.OnAot), calls));
        text.Append(NotBetter.Instructions($"{sdk.Safe()}, compact System.Linq", pairs));
        StepSummary.Publish(text.ToString(), tool);
        var failures = NativeAotRule.Failures(rows).ToList();
        failures.ForEach(tool.Output.WriteLine);
        return failures.Count == 0 ? 0 : 1;
    }
}
