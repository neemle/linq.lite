using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Where System.Linq composes no Select, a generic site starts a new part: it pulls its elements from the part before.
internal static class ChainParts
{
    public static IEnumerable<ChainPlan> Of(ChainPlan plan)
    {
        var from = 0;
        foreach (var cut in Cuts([.. plan.Stages]))
        {
            yield return Part(plan, from, cut) with { Terminal = Pulled(plan) };
            from = cut;
        }

        yield return Part(plan, from, plan.Stages.Length);
    }

    public static int PullOverACount(IReadOnlyList<Stage> stages) => Cuts(stages)
        .Where(cut => stages.Take(cut).Any(stage => stage.ArgumentKind == ArgumentKind.Count))
        .DefaultIfEmpty(-1)
        .First();

    private static IEnumerable<int> Cuts(IReadOnlyList<Stage> stages) => Enumerable.Range(0, stages.Count)
        .SkipWhile(link => !OperatorTraits.Maps(stages[link].Operator))
        .Skip(1)
        .Where(link => OperatorTraits.Maps(stages[link].Operator)
            && (OperatorTraits.Indexed(stages[link].Operator) || OperatorTraits.Indexed(stages[link - 1].Operator)));

    private static ChainPlan Part(ChainPlan plan, int from, int end) => plan with
    {
        ElementType = from == 0 ? plan.ElementType : plan.Stages[from - 1].ResultElementType,
        Stages = [.. plan.Stages.Skip(from).Take(end - from)],
    };

    private static Terminal Pulled(ChainPlan plan) => new(TerminalKind.AggregateSeed, "void", plan.Terminal.Location);
}
