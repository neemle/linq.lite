using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed record PartitionGroup(int Number, IReadOnlyList<int> Links, bool Window)
{
    public int Position => Links[0];

    public string Named(string stem) => Number == 0 ? stem : stem + Number;

    public static bool Partitions(Stage stage) => stage.ArgumentKind is ArgumentKind.Count or ArgumentKind.Range;

    public static IReadOnlyList<PartitionGroup> Of(ChainPlan plan) =>
    [
        .. Enumerable.Range(0, plan.Stages.Length)
            .Where(link => Partitions(plan.Stages[link]))
            .GroupBy(link => plan.Stages.Take(link).Count(stage => OperatorTraits.Filters(stage.Operator)))
            .Select((links, number) => new PartitionGroup(number, [.. links], number == 0 && links.Key == 0)),
    ];
}
