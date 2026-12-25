using System.Collections.Generic;

namespace LinqLite.Emit.Core;

// What the unit table says System.Linq does besides walking: which links move a window, whose selectors it leaves out.
internal static class UnitReading
{
    private static readonly HashSet<TerminalEmission> ByPosition =
    [
        TerminalEmission.AnyCheapLength, TerminalEmission.LastAtEnd, TerminalEmission.LastOrDefaultAtEnd,
        TerminalEmission.ElementAtIndexed, TerminalEmission.ElementAtOrDefaultIndexed,
    ];

    // Both are link positions; a chain the table does not follow to its end reads as nothing.
    public static (int[] Window, int[] Elided) Of(ChainPlan plan)
    {
        var state = UnitTable.Start(plan.Root);
        List<int> window = [];
        List<int> maps = [];
        for (var link = 0; link < plan.Stages.Length; link++)
        {
            var stage = plan.Stages[link];
            if (state.Edge(LinkStep.Of(stage)) is not { } edge)
            {
                return ([], []);
            }

            state = edge.Next;
            if (stage.ArgumentKind is ArgumentKind.Count or ArgumentKind.Range && state.Window == state)
            {
                window.Add(link);
            }

            if (OperatorTraits.Maps(stage.Operator))
            {
                maps.Add(link);
            }
        }

        // A selector runs for no element the answer is not read from, nor for one outside a window.
        var left = state.Kind == UnitKind.IListSkipTakeSelect
            || (state.Answer(plan.Terminal.Kind) is { } emission && ByPosition.Contains(emission));
        return ([.. window], left ? [.. maps] : []);
    }
}
