using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class TimeSummary
{
    private const string Columns =
        "| scenario | off ns | on ns | on/off | on - off ns | rounds above | verdict |\n"
        + "|---|---|---|---|---|---|---|\n";

    public static string Build(string label, string cpu, IReadOnlyList<TimeRow> rows)
    {
        var findings = rows.Where(r => r.On.Outcome == TimeOutcome.Slower)
            .OrderByDescending(r => r.On.Ratio)
            .ToList();
        var text = new StringBuilder(Header(label, cpu));
        text.Append(Counts(rows)).Append(Proof(rows));
        text.Append($"\n**Findings, generated code slower beyond the margin: {findings.Count}**\n\n");
        if (findings.Count > 0)
        {
            text.Append(Table(findings));
        }

        text.Append($"\n<details><summary>All {rows.Count} scenarios</summary>\n\n");
        return text.Append(Table(rows)).Append("\n</details>\n\n").ToString();
    }

    public static string Row(TimeRow row)
    {
        var off = FixedFormat.Format(row.Off, 1);
        var on = FixedFormat.Format(row.On.Nanoseconds, 1);
        var ratio = FixedFormat.Format(row.On.Ratio, 3);
        var difference = FixedFormat.Format(row.On.Difference, 1);
        var above = $"{row.On.Above}/{row.Rounds}";
        return $"| {row.Name} | {off} | {on} | {ratio} | {difference} | {above} | {Word(row.On.Outcome)} |";
    }

    public static string Word(TimeOutcome outcome)
    {
        return outcome switch
        {
            TimeOutcome.Slower => "slower",
            TimeOutcome.Faster => "faster",
            TimeOutcome.Same => "within the margin",
            _ => "not separated",
        };
    }

    private static string Header(string label, string cpu)
    {
        return $"### Run time, generator on against off: {label}\n\n"
            + $"Host CPU: {cpu}. Each round starts new processes, off, on and a second off, on one processor; a "
            + "scenario is sampled by the three one after another. Margin, per round: more than a tenth of the off "
            + "time and more than 1 ns. Slower: beyond it in 24 of 26 rounds. Within: at most 2 of the first 12 "
            + "rounds beyond it on either side. Anything else is not separated and is neither a pass nor a failure. "
            + "This report gates nothing.\n\n";
    }

    private static string Counts(IReadOnlyList<TimeRow> rows)
    {
        var text = new StringBuilder("| verdict | on against off | off against a second off |\n|---|---|---|\n");
        foreach (var outcome in Enum.GetValues<TimeOutcome>())
        {
            var on = rows.Count(r => r.On.Outcome == outcome);
            var control = rows.Count(r => r.Control.Outcome == outcome);
            text.Append($"| {Word(outcome)} | {on} | {control} |\n");
        }

        return text.ToString();
    }

    // The margin holds on a run only when two processes of one binary are never judged slower or faster.
    private static string Proof(IReadOnlyList<TimeRow> rows)
    {
        var wrong = rows.Where(r => r.Control.Outcome is TimeOutcome.Slower or TimeOutcome.Faster)
            .Select(r => r.Name)
            .ToList();
        var names = string.Join(", ", wrong);
        return wrong.Count == 0
            ? "\nControl: no scenario of the off binary was judged different from itself.\n"
            : $"\nControl: the margin does NOT hold on this run, off differs from off in: {names}.\n";
    }

    private static string Table(IEnumerable<TimeRow> rows)
    {
        return Columns + string.Concat(rows.Select(row => Row(row) + "\n"));
    }
}
