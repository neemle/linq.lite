using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal sealed record PartitionGroup(int Number, IReadOnlyList<int> Links, bool Window)
{
    public int Position => Links[0];

    public string Named(string stem) => Number == 0 ? stem : stem + Number;

    public static IReadOnlyList<PartitionGroup> Of(ChainPlan plan)
    {
        var filters = 0;
        var links = new List<(int Link, int Filters)>();
        for (var link = 0; link < plan.Stages.Length; link++)
        {
            var stage = plan.Stages[link];
            if (stage.ArgumentKind == ArgumentKind.Count)
            {
                links.Add((link, filters));
            }

            filters += OperatorTraits.Filters(stage.Operator) ? 1 : 0;
        }

        return
        [
            .. links.GroupBy(pair => pair.Filters, pair => pair.Link).Select(
                (group, number) => new PartitionGroup(number, [.. group], number == 0 && group.Key == 0)),
        ];
    }
}
