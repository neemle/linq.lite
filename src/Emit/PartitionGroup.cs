using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed record PartitionGroup(int Number, IReadOnlyList<int> Links, bool Window)
{
    public int Position => Links[0];

    public string Named(string stem) => Number == 0 ? stem : stem + Number;

    public static bool Partitions(Stage stage) => stage.ArgumentKind is ArgumentKind.Count or ArgumentKind.Range;

    public static IReadOnlyList<PartitionGroup> Of(ChainPlan plan) => Of(plan, new Dictionary<int, RangeForm>());

    public static IReadOnlyList<PartitionGroup> Of(ChainPlan plan, IReadOnlyDictionary<int, RangeForm> forms) =>
    [
        .. Enumerable.Range(0, plan.Stages.Length)
            .Where(link => Partitions(plan.Stages[link])
                && forms.GetValueOrDefault(link) is RangeForm.FromStart or RangeForm.Counted)
            .GroupBy(link => Enumerable.Range(0, link).Count(before =>
                Separates(plan.Stages[before]) || forms.ContainsKey(before)))
            .Select((links, number) => new PartitionGroup(
                number,
                [.. links],
                number == 0 && links.Key == 0 && plan.Root != RootKind.Collection)),
    ];

    private static bool Separates(Stage stage) =>
        OperatorTraits.Filters(stage.Operator) || OperatorTraits.Indexed(stage.Operator);
}
