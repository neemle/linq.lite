using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class StrictSummary
{
    // A job summary holds 1 MB; the artifact holds every row.
    private const int MostRows = 600;

    private const string Columns = "shape\truntime\tlength\tbytes off\tbytes on\tinstr off\tinstr on\tfails";

    public static string Markdown(string heading, StrictVerdict verdict)
    {
        var failing = verdict.Rows.Where(row => row.Fails.Count > 0).ToList();
        var text = new StringBuilder($"### Strict gate, {heading}\n\n");
        text.Append($"Rows measured: {verdict.Rows.Count}. Failing: {failing.Count} "
            + $"(bytes {With(failing, "bytes")}, instructions {With(failing, "instructions")}, "
            + $"result {With(failing, "result")}). Shapes left on System.Linq: {verdict.Left.Count}. "
            + $"Ledger and leg problems: {verdict.Problems.Count}.\n");
        Problems(text, verdict.Problems);
        Failing(text, failing);
        Left(text, verdict.Left);
        return text.ToString();
    }

    // Every measured row, tab separated; the last column is what the row fails, empty when it passes.
    public static string Table(StrictVerdict verdict)
    {
        var lines = verdict.Rows.Select(row => string.Join('\t', Cells(row.Row, row.Fails)));
        return string.Join('\n', lines.Prepend(Columns)) + "\n";
    }

    private static int With(List<(StrictRow Row, IReadOnlyList<string> Fails)> rows, string rule)
    {
        return rows.Count(row => row.Fails.Contains(rule));
    }

    private static void Problems(StringBuilder text, IReadOnlyList<string> problems)
    {
        if (problems.Count > 0)
        {
            text.Append('\n').Append(string.Join('\n', problems.Select(problem => $"- {problem.Safe()}")));
            text.Append('\n');
        }
    }

    private static void Failing(StringBuilder text, List<(StrictRow Row, IReadOnlyList<string> Fails)> failing)
    {
        if (failing.Count == 0)
        {
            return;
        }

        text.Append("\n| shape | runtime | length | bytes off | bytes on | instr off | instr on | fails |\n"
            + "|---|---|---|---|---|---|---|---|\n");
        foreach (var (row, fails) in failing.Take(MostRows))
        {
            text.Append($"| {string.Join(" | ", Cells(row, fails))} |\n");
        }

        if (failing.Count > MostRows)
        {
            text.Append($"\n{failing.Count - MostRows} more rows are in the artifact.\n");
        }
    }

    private static void Left(StringBuilder text, IReadOnlyList<(StrictOutcome Outcome, LedgerShape? Entry)> left)
    {
        if (left.Count == 0)
        {
            return;
        }

        text.Append("\n| left on System.Linq | ledger | reason | the generator says |\n|---|---|---|---|\n");
        foreach (var (outcome, entry) in left.OrderBy(one => one.Outcome.Shape, System.StringComparer.Ordinal))
        {
            text.Append($"| {outcome.Shape} | {entry?.Status} | {entry?.Reason} | {outcome.Note.Safe()} |\n");
        }
    }

    private static string[] Cells(StrictRow row, IReadOnlyList<string> fails)
    {
        return
        [
            row.Shape, row.Runtime, $"{row.Length}", $"{row.OffBytes}", $"{row.OnBytes}",
            FixedFormat.Format(row.OffPerCall, 1), FixedFormat.Format(row.OnPerCall, 1), string.Join(' ', fails),
        ];
    }
}
