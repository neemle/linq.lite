using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed record PartitionGroup(int Number, IReadOnlyList<int> Links, bool Window)
{
    public int Position => Links[0];

    public string Named(string stem) => Number == 0 ? stem : stem + Number;

    public static IReadOnlyList<PartitionGroup> Of(ChainPlan plan) =>
    [
        .. Enumerable.Range(0, plan.Stages.Length)
            .Where(link => plan.Stages[link].ArgumentKind == ArgumentKind.Count)
            .GroupBy(link => plan.Stages.Take(link).Count(Separates))
            .Select((links, number) => new PartitionGroup(number, [.. links], number == 0 && links.Key == 0)),
    ];

    private static bool Separates(Stage stage) =>
        OperatorTraits.Filters(stage.Operator) || OperatorTraits.Indexed(stage.Operator);
}
