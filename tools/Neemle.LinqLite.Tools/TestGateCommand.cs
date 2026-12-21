using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class TestGateCommand : ICommand
{
    public string Name => "test-gate";

    public int Run(string[] args)
    {
        if (args.Length != 1)
        {
            throw new ToolFailure("usage: test-gate <manifest dir>");
        }

        var failed = NeedsResults.NotSuccessful(Environment.GetEnvironmentVariable("NEEDS"));
        if (failed.Count > 0)
        {
            throw new ToolFailure($"not every needed job succeeded: {string.Join("; ", failed)}");
        }

        var shards = ManifestFiles.ReadAll<ShardManifest>(args[0], "shard-*.json");
        StepSummary.Publish(Summary(shards));
        var problems = ShardChecks.Problems(shards);
        problems.ToList().ForEach(p => Console.Error.WriteLine($"FAIL {p}"));
        return problems.Count == 0 ? 0 : 1;
    }

    private static string Summary(IReadOnlyList<ShardManifest> shards)
    {
        var numbers = shards.Select(s => s.Listed).Distinct();
        var listed = string.Join(", ", numbers);
        var run = shards.Sum(s => s.Totals.Total);
        return $"- test cases listed: {listed}\n- test cases run: {run}\n- shards: {shards.Count}\n";
    }
}
