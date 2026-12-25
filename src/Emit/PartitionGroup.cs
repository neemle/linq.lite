using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed record PartitionGroup(int Number, IReadOnlyList<int> Links, bool Window)
{
    public int Position => Links[0];

    public string Named(string stem) => Number == 0 ? stem : stem + Number;

    public static bool Partitions(Stage stage) => stage.ArgumentKind is ArgumentKind.Count or ArgumentKind.Range;

    public static IReadOnlyList<PartitionGroup> Of(ChainPlan plan) => Of(plan, new Dictionary<int, RangeForm>());

    public static IReadOnlyList<PartitionGroup> Of(
        ChainPlan plan, IReadOnlyDictionary<int, RangeForm> forms, bool pulls = false)
    {
        var cuts = 0;
        var links = new List<(int Link, int Cuts)>();
        for (var link = 0; link < plan.Stages.Length; link++)
        {
            var stage = plan.Stages[link];
            if (Partitions(stage) && forms.GetValueOrDefault(link) is RangeForm.FromStart or RangeForm.Counted)
            {
                links.Add((link, cuts));
            }

            cuts += Separates(stage) || forms.ContainsKey(link) ? 1 : 0;
        }

        return
        [
            .. links.GroupBy(pair => pair.Cuts, pair => pair.Link)
                .Where(group => group.Key > 0 || !RootTraits.Generated(plan.Root))
                .Select((group, number) => new PartitionGroup(
                    number,
                    [.. group],
                    number == 0 && group.Key == 0 && Positioned(plan, pulls))),
        ];
    }

    private static bool Positioned(ChainPlan plan, bool pulls) => !pulls && plan.Root != RootKind.Collection;

    private static bool Separates(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence
        || OperatorTraits.Bars(stage.Operator);
}
