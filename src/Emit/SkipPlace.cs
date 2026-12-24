using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Where the counts behind one filter may begin to cut: at the first Take, or at a Skip before it that is above zero.
internal sealed record SkipPlace(int Stage, IReadOnlyList<int> Skips, bool Takes)
{
    public static IReadOnlyList<SkipPlace> Of(ChainPlan plan, PartitionGroup group)
    {
        var places = new List<SkipPlace>();
        foreach (var run in group.Links.GroupBy(link => Before(plan, link)))
        {
            int[] skips = [.. run.TakeWhile(link => plan.Stages[link].Operator == OperatorKind.Skip)];
            places.Add(new SkipPlace(run.First(), skips, skips.Length < run.Count()));
            if (places[^1].Takes)
            {
                break;
            }
        }

        return places;
    }

    private static int Before(ChainPlan plan, int link) =>
        plan.Stages.Take(link).Count(stage => stage.ArgumentKind != ArgumentKind.Count);
}
