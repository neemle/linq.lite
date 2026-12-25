using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Ordering behind GroupBy: taken only with Where, Select, Skip, Take around it into array or list (LINQ-517).
internal static class GatheredLinks
{
    public static int? Refused(List<OperatorKind> links, TerminalKind terminal)
    {
        var grouped = links.FindIndex(GroupForm.Is);
        var ordering = grouped < 0 ? -1 : links.FindIndex(grouped, OperatorTraits.Orders);
        if (ordering < 0)
        {
            return null;
        }

        var other = links.Take(ordering).Select((op, at) => (op, at))
            .FirstOrDefault(link => link.at != grouped && !Plain(link.op), (default, -1)).at;
        if (other >= 0)
        {
            return System.Math.Max(other, grouped);
        }

        if (terminal is not (TerminalKind.ToList or TerminalKind.ToArray))
        {
            return ordering;
        }

        var end = Past(links, ordering, OperatorTraits.OrdersByKey);
        end = Past(links, end, OperatorTraits.Windows);
        end = Past(links, end, op => op == OperatorKind.Select);
        return end < links.Count ? end : null;
    }

    private static bool Plain(OperatorKind op) => op is OperatorKind.Where or OperatorKind.Select;

    private static int Past(List<OperatorKind> links, int from, System.Func<OperatorKind, bool> taken)
    {
        while (from < links.Count && taken(links[from]))
        {
            from++;
        }

        return from;
    }
}
