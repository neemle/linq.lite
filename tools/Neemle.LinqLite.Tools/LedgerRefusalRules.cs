using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class LedgerRefusalRules
{
    public static IEnumerable<string> Problems(Ledger ledger)
    {
        var generated = ledger.Shapes.Where(shape => shape.Status == Ledger.Generated)
            .SelectMany(shape => LedgerCells.Of(ledger, shape))
            .ToList();
        return ledger.Refused.SelectMany((refusal, at) => Refusal(ledger, refusal, $"refusal {at + 1}", generated));
    }

    private static IEnumerable<string> Refusal(
        Ledger ledger, LedgerRefusal refusal, string owner, List<LedgerCell> generated)
    {
        var named = Named(ledger, refusal, owner).ToList();
        if (named.Count > 0)
        {
            return named;
        }

        var reason = LedgerReasons.Problems(ledger, owner, refusal.Reason, refusal.Run);
        var dead = ledger.Families.SelectMany(family => LedgerCells.Of(ledger, family))
            .Any(cell => LedgerCounts.Matches(refusal, cell))
            ? []
            : new[] { $"{owner} matches no cell" };
        var contradicted = generated.Where(cell => LedgerCounts.Matches(refusal, cell))
            .Select(cell => $"{owner} refuses the cell {cell.Key} that a shape shows as generated")
            .Distinct();
        return reason.Concat(dead).Concat(contradicted);
    }

    private static IEnumerable<string> Named(Ledger ledger, LedgerRefusal refusal, string owner)
    {
        foreach (var name in refusal.Families.Where(name => name != "*"
            && !ledger.Families.Any(family => family.Name == name)))
        {
            yield return $"{owner}: '{name}' is no family";
        }

        foreach (var (dimension, values) in refusal.Where)
        {
            if (!ledger.Dimensions.TryGetValue(dimension, out var known))
            {
                yield return $"{owner}: '{dimension}' is no dimension";
                continue;
            }

            foreach (var value in values.Except(known))
            {
                yield return $"{owner}: '{value}' is no value of {dimension}";
            }
        }
    }
}
