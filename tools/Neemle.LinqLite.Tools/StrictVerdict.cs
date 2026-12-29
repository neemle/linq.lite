using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// What a run says: every row with what it fails, the shapes left on System.Linq and where the ledger disagrees.
internal sealed record StrictVerdict(
    IReadOnlyList<(StrictRow Row, IReadOnlyList<string> Fails)> Rows,
    IReadOnlyList<(StrictOutcome Outcome, LedgerShape? Entry)> Left,
    IReadOnlyList<string> Problems)
{
    public bool Passes => Problems.Count == 0 && Rows.All(row => row.Fails.Count == 0);

    public static StrictVerdict Of(Ledger ledger, IReadOnlyList<StrictManifest> legs)
    {
        var margin = ledger.Margin;
        var rows = legs.SelectMany(leg => leg.Rows)
            .OrderBy(row => row.Shape, System.StringComparer.Ordinal)
            .ThenBy(row => row.Runtime, System.StringComparer.Ordinal)
            .ThenBy(row => row.Length)
            .Select(row => (row, StrictRule.Failures(row, margin)))
            .ToList();
        var listed = ledger.Shapes.GroupBy(shape => shape.Name)
            .ToDictionary(group => group.Key, group => group.First());
        var outcomes = legs.SelectMany(leg => leg.Shapes).ToList();
        var left = outcomes.Where(outcome => !outcome.Taken)
            .Select(outcome => (outcome, listed.GetValueOrDefault(outcome.Shape)))
            .ToList();
        var shards = legs.Select(leg => new ShardSpec(leg.Index, leg.Count)).ToList();
        var problems = ShardIndexes.Problems(shards, "leg")
            .Concat(outcomes.SelectMany(outcome => Disagrees(outcome, listed.GetValueOrDefault(outcome.Shape))))
            .Concat(Unmeasured(outcomes, rows.Select(row => row.row)))
            .ToList();
        return new StrictVerdict(rows, left, problems);
    }

    private static IEnumerable<string> Unmeasured(IEnumerable<StrictOutcome> outcomes, IEnumerable<StrictRow> rows)
    {
        var measured = rows.Select(row => (row.Shape, row.Runtime)).ToHashSet();
        string[] runtimes = [StrictBuild.Jit, StrictBuild.Aot];
        return outcomes.Where(outcome => outcome.Taken)
            .SelectMany(outcome => runtimes.Where(runtime => !measured.Contains((outcome.Shape, runtime)))
                .Select(runtime => $"shape {outcome.Shape} is taken and has no measured row on {runtime}"));
    }

    private static IEnumerable<string> Disagrees(StrictOutcome outcome, LedgerShape? entry)
    {
        if (outcome.Differs is { } differs)
        {
            yield return $"shape {outcome.Shape}: {differs}";
        }

        if (entry is null)
        {
            yield return $"shape {outcome.Shape} is not in the ledger";
        }
        else if (entry.Status == Ledger.Generated && !outcome.Taken)
        {
            yield return $"the ledger says generated, the generator leaves {outcome.Shape}: {outcome.Note}";
        }
        else if (entry.Status != Ledger.Generated && outcome.Taken)
        {
            yield return $"the ledger says {entry.Status}, the generator takes {outcome.Shape}";
        }
    }
}
