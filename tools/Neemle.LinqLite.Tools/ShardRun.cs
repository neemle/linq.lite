using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ShardRun
{
    public const int DefaultBudget = 1_000_000;

    private const string LongRunningSeconds = "300";

    public static ShardRunResult Execute(ShardRunPlan plan)
    {
        Directory.CreateDirectory(plan.Directory);
        var exit = 0;
        var totals = RunTotals.None;
        var batches = ArgumentBatches.Split(plan.Ids, plan.Budget)
            .Concat(plan.Apart.Select<string, IReadOnlyList<string>>(id => [id]))
            .ToList();
        for (var number = 0; number < batches.Count; number++)
        {
            var stem = Path.Join(plan.Directory, $"result-{plan.Label}-{number}");
            if (ProcessRunner.Inherit(plan.Executable, Arguments(stem, batches[number])) != 0)
            {
                exit = 1;
            }

            totals = totals.Plus(File.Exists($"{stem}.xml") ? RunTotals.Read($"{stem}.xml") : RunTotals.None);
        }

        return new ShardRunResult(exit, totals);
    }

    private static IEnumerable<string> Arguments(string stem, IEnumerable<string> ids)
    {
        string[] results = ["-result-xml", $"{stem}.xml", "-result-trx", $"{stem}.trx"];
        string[] fixedArguments =
            ["-preEnumerateTheories", "-noColor", "-longRunning", LongRunningSeconds, .. results];
        return fixedArguments.Concat(ids.SelectMany(id => new[] { "-id", id }));
    }
}
