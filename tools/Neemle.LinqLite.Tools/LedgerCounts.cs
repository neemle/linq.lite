using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The one status of every cell: that of the shape standing on it, else a refusal that matches it, else not built.
internal static class LedgerCounts
{
    public static IReadOnlyList<LedgerCount> Of(Ledger ledger)
    {
        var shapes = ledger.Shapes.Where(shape => shape.Claims)
            .SelectMany(shape => LedgerCells.Of(ledger, shape).Select(cell => (cell.Key, shape.Status)))
            .GroupBy(pair => pair.Key, pair => pair.Status)
            .ToDictionary(group => group.Key, group => group.First());
        return ledger.Families.Select(family => Count(ledger, family, shapes)).ToList();
    }

    public static bool Matches(LedgerRefusal refusal, LedgerCell cell)
    {
        if (!refusal.Families.Contains("*") && !refusal.Families.Contains(cell.Family))
        {
            return false;
        }

        return refusal.Where.All(wanted => cell.Values.TryGetValue(wanted.Key, out var value)
            && wanted.Value.Contains(value));
    }

    private static LedgerCount Count(Ledger ledger, LedgerFamily family, Dictionary<string, string> shapes)
    {
        var (generated, refused, open) = (0, 0, 0);
        foreach (var cell in LedgerCells.Of(ledger, family))
        {
            var status = Status(ledger, cell, shapes);
            generated += status == Ledger.Generated ? 1 : 0;
            refused += status == Ledger.Refusal ? 1 : 0;
            open += status == Ledger.NotBuilt ? 1 : 0;
        }

        return new LedgerCount(family.Name, family.Done, generated, refused, open);
    }

    private static string Status(Ledger ledger, LedgerCell cell, Dictionary<string, string> shapes)
    {
        if (shapes.TryGetValue(cell.Key, out var status))
        {
            return status;
        }

        return ledger.Refused.Any(refusal => Matches(refusal, cell)) ? Ledger.Refusal : Ledger.NotBuilt;
    }
}
