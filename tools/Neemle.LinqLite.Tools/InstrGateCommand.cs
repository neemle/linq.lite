using System;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class InstrGateCommand : ICommand
{
    public string Name => "instr-gate";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolFailure("usage: instr-gate <sdk> <manifest dir>");
        }

        var failed = NeedsResults.NotSuccessful(Environment.GetEnvironmentVariable("NEEDS"));
        if (failed.Count > 0)
        {
            throw new ToolFailure($"not every needed job succeeded: {string.Join("; ", failed)}");
        }

        var expected = ExpectedNames.Read(RepoRoot.Find());
        var legs = ManifestFiles.ReadAll(args[1]);
        Console.WriteLine($"scenarios in expected.txt: {expected.Count}");
        Console.WriteLine($"scenarios measured: {legs.Sum(l => l.Scenarios.Count)}");
        var problems = GateChecks.Problems(expected, legs);
        if (problems.Count > 0)
        {
            throw new ToolFailure(string.Join('\n', problems.Select(p => $"FAIL {p}")));
        }

        var rows = GateChecks.Merge(expected, legs);
        Publish(InstrSummary.Build(args[0], legs, rows));
        var failures = NativeAotRule.Failures(rows).ToList();
        failures.ForEach(f => Console.Error.WriteLine(f));
        return failures.Count == 0 ? 0 : 1;
    }

    private static void Publish(string summary)
    {
        Console.Write(summary);
        var file = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
        if (!string.IsNullOrEmpty(file))
        {
            File.AppendAllText(file, summary);
        }
    }
}
