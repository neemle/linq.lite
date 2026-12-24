using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class PruneSummary
{
    public static void Write(IReadOnlyList<(string Outcome, WorkflowRun Run)> results, TextWriter output)
    {
        foreach (var group in results.GroupBy(result => result.Run.Workflow))
        {
            var kept = group.Count(result => result.Outcome == "kept");
            var deleted = group.Count(result => result.Outcome == "deleted");
            var gone = group.Count(result => result.Outcome == "gone");
            var title = group.First().Run.Name;
            output.WriteLine(
                $"workflow {group.Key} {title}: listed {group.Count()}, "
                + $"kept {kept}, deleted {deleted}, already gone {gone}");
        }
    }
}
