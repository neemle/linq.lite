using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// What the unit table says System.Linq does besides walking: windows, selectors left out and a walk from the end.
internal static class UnitReading
{
    private static readonly HashSet<TerminalEmission> ByCount = [TerminalEmission.AnyCheapLength];

    private static readonly HashSet<TerminalEmission> FromEnd =
        [TerminalEmission.LastFromEnd, TerminalEmission.LastOrDefaultFromEnd];

    private static readonly HashSet<TerminalEmission> OneElement =
    [
        TerminalEmission.LastAtEnd, TerminalEmission.LastOrDefaultAtEnd,
        TerminalEmission.LastFromEnd, TerminalEmission.LastOrDefaultFromEnd,
        TerminalEmission.LastFullScan, TerminalEmission.LastOrDefaultFullScan,
        TerminalEmission.ElementAtIndexed, TerminalEmission.ElementAtOrDefaultIndexed,
        TerminalEmission.ElementAtCounted, TerminalEmission.ElementAtOrDefaultCounted,
    ];

    public static (int[] Window, int[] Elided, bool FromEnd) Of(ChainPlan plan)
    {
        var state = UnitTable.Start(plan.Root);
        List<int> window = [];
        List<int> maps = [];
        var filtered = -1;
        for (var link = 0; link < plan.Stages.Length; link++)
        {
            var stage = plan.Stages[link];
            if (state.Edge(LinkStep.Of(stage)) is not { } edge)
            {
                return ([], [], false);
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
            else
            {
                filtered = link;
            }
        }

        return ([.. window], Left(state, plan.Terminal.Kind, maps, filtered), Backward(state, plan.Terminal.Kind));
    }

    // A terminal that answers with one element runs the selectors behind the last other link for that element only.
    private static int[] Left(UnitState state, TerminalKind terminal, List<int> maps, int filtered)
    {
        var emission = state.Answer(terminal);
        if (emission is { } one && OneElement.Contains(one))
        {
            return [.. maps.Where(link => link > filtered)];
        }

        var counted = emission is { } count && ByCount.Contains(count);
        return counted || state.Kind == UnitKind.IListSkipTakeSelect ? [.. maps] : [];
    }

    private static bool Backward(UnitState state, TerminalKind terminal) =>
        state.Answer(terminal) is { } emission && FromEnd.Contains(emission);
}
