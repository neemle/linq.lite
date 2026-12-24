using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class OverlapSummary
{
    public static string Build(string label, string cpu, IReadOnlyList<OverlapRun> runs)
    {
        var text = new StringBuilder($"### Time of a chain while threads share its site: {label}\n\n");
        text.Append($"Host CPU: {cpu}. Nanoseconds for one chain of one thread, the fastest of five rounds; ");
        text.Append("System.Linq and then the generated chain. compacted: after two compacting collections. ");
        text.Append("No gate reads this.\n\n");
        text.Append("| work | threads | collections |");
        text.Append(string.Concat(runs.Select(run => $" {run.Name}: System.Linq | {run.Name}: ours |")) + "\n");
        text.Append("|---|---|---|" + string.Concat(runs.Select(_ => "---|---|")) + "\n");
        foreach (var row in runs[0].Rows)
        {
            text.Append($"| {row.Work} | {row.Threads} | {row.Phase} |");
            text.Append(string.Concat(runs.Select(run => Cells(run, row))) + "\n");
        }

        return text.Append('\n').Append(string.Concat(runs.Select(Above))).ToString();
    }

    private static string Cells(OverlapRun run, OverlapRow key)
    {
        var found = run.Rows.FirstOrDefault(
            row => row.Work == key.Work && row.Threads == key.Threads && row.Phase == key.Phase);
        return found is null
            ? " - | - |"
            : $" {FixedFormat.Format(found.Linq, 1)} | {FixedFormat.Format(found.Ours, 1)} |";
    }

    private static string Above(OverlapRun run)
    {
        var above = run.Rows.Count(row => row.Ours > row.Linq);
        return $"{run.Name}: {above} of {run.Rows.Count} rows above System.Linq.\n";
    }
}
