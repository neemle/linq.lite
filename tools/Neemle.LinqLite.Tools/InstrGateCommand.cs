using System;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class InstrGateCommand(ToolContext? context = null) : ICommand
{
    public string Name => "instr-gate";

    public int Run(string[] args)
    {
        if (args.Length is < 2 or > 3)
        {
            throw new ToolFailure("usage: instr-gate <sdk> <manifest dir> [heading]");
        }

        var tool = context ?? ToolContext.Process;
        if (args.Length == 3)
        {
            StepSummary.Publish($"## {args[2].Safe()}\n", tool);
        }

        var failed = NeedsResults.NotSuccessful(tool.Variable("NEEDS"));
        if (failed.Count > 0)
        {
            throw new ToolFailure($"not every needed job succeeded: {string.Join("; ", failed)}");
        }

        var expected = ExpectedNames.Read(RepoRoot.Find());
        var legs = ManifestFiles.ReadAll(args[1]);
        tool.Output.WriteLine($"scenarios in expected.txt: {expected.Count}");
        tool.Output.WriteLine($"scenarios measured: {legs.Sum(l => l.Scenarios.Count)}");
        var problems = GateChecks.Problems(expected, legs);
        if (problems.Count > 0)
        {
            throw new ToolFailure(string.Join('\n', problems.Select(p => $"FAIL {p}")));
        }

        var rows = GateChecks.Merge(expected, legs);
        var architecture = args.Length == 3 ? args[2].Safe() : null;
        var listed = InstrSummary.NotStrictlyBetter(args[0], rows, legs[0].Calls, architecture);
        var heading = args.Length == 3 ? args[2] : null;
        var warned = InstrWarningReport.Listed(rows, legs[0].Calls, tool, heading);
        StepSummary.Publish(InstrSummary.Build(args[0], legs, rows) + warned + listed, tool);
        var failures = NativeAotRule.Failures(InstrWarnings.Enforced(rows, "NativeAOT", heading))
            .Concat(JitRule.Failures(InstrWarnings.Enforced(rows, "JIT", heading)))
            .ToList();
        failures.ForEach(f => Console.Error.WriteLine(f));
        return failures.Count == 0 ? 0 : 1;
    }
}
