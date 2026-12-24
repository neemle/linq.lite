using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The Skip and Take links that fold into one window or one counter; behind an index link they count in the walk.
internal sealed record PartitionGroup(int Number, IReadOnlyList<int> Links, bool Window)
{
    public int Position => Links[0];

    public string Named(string stem) => Number == 0 ? stem : stem + Number;

    public static IReadOnlyList<PartitionGroup> Of(ChainPlan plan) =>
    [
        .. Enumerable.Range(0, plan.Stages.Length)
            .Where(link => plan.Stages[link].ArgumentKind == ArgumentKind.Count)
            .GroupBy(link => plan.Stages.Take(link).Count(stage => OperatorTraits.Filters(stage.Operator)))
            .Select((links, number) => new PartitionGroup(
                number,
                [.. links],
                number == 0 && links.Key == 0 && plan.Root != RootKind.Collection && !FollowsAnIndex(plan, links))),
    ];

    private static bool FollowsAnIndex(ChainPlan plan, IEnumerable<int> links) =>
        plan.Stages.Take(links.First()).Any(stage => OperatorTraits.Indexed(stage.Operator));
}
