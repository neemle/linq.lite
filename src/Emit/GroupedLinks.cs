using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The links a GroupBy stands between; beside any other the chain is System.Linq's.
internal static class GroupedLinks
{
    private static readonly HashSet<OperatorKind> Ahead =
    [
        OperatorKind.Where, OperatorKind.Select, OperatorKind.WhereIndexed, OperatorKind.SelectIndexed,
        OperatorKind.Skip, OperatorKind.Take, OperatorKind.TakeWhile, OperatorKind.TakeWhileIndexed,
        OperatorKind.SkipWhile, OperatorKind.SkipWhileIndexed, OperatorKind.Distinct,
        OperatorKind.DistinctComparer, OperatorKind.SelectMany, OperatorKind.SelectManyIndexed,
        OperatorKind.SelectManyResult, OperatorKind.SelectManyResultIndexed,
    ];

    // Skip, Take, a range and the links that add have their own classes over the grouping iterators.
    private static readonly HashSet<OperatorKind> Behind =
    [
        OperatorKind.Where, OperatorKind.Select, OperatorKind.WhereIndexed, OperatorKind.SelectIndexed,
        OperatorKind.TakeWhile, OperatorKind.TakeWhileIndexed, OperatorKind.SkipWhile,
        OperatorKind.SkipWhileIndexed, OperatorKind.Index, OperatorKind.SelectMany,
        OperatorKind.SelectManyIndexed, OperatorKind.SelectManyResult, OperatorKind.SelectManyResultIndexed,
    ];

    // A read as a wider type goes by another walk of the table, which knows no grouping.
    public static int? Widened(ChainPlan plan)
    {
        var grouped = plan.Stages.ToList().FindIndex(stage => GroupForm.Is(stage.Operator));
        return grouped >= 0 && (plan.Terminal.Viewed || plan.Stages.Any(stage => stage.Viewed)) ? grouped : null;
    }

    public static int? Refused(List<OperatorKind> links)
    {
        var grouped = links.FindIndex(GroupForm.Is);
        if (grouped < 0)
        {
            return null;
        }

        for (var at = 0; at < links.Count; at++)
        {
            if (at != grouped && !(at < grouped ? Ahead : Behind).Contains(links[at]))
            {
                return at < grouped ? grouped : at;
            }
        }

        return null;
    }
}
