using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class PrunePlan
{
    public static IEnumerable<(string Verdict, WorkflowRun Run)> Of(
        IEnumerable<WorkflowRun> runs, PruneSettings settings)
    {
        var seen = new Dictionary<string, long>();
        var newest = runs
            .OrderByDescending(run => run.Created, StringComparer.Ordinal)
            .ThenByDescending(run => run.Id, StringComparer.Ordinal);
        foreach (var run in newest)
        {
            var rank = seen.GetValueOrDefault(run.Workflow) + 1;
            seen[run.Workflow] = rank;
            yield return (Verdict(run, rank, settings), run);
        }
    }

    private static string Verdict(WorkflowRun run, long rank, PruneSettings settings)
    {
        if (run.Id == settings.Self || run.Status != "completed")
        {
            return "busy";
        }

        var young = (settings.Now - run.Instant).TotalDays < settings.Window;
        return rank <= settings.Keep || young ? "keep" : "delete";
    }
}
