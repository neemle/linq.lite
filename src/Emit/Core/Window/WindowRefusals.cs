using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The windows the core does not write; each keeps the chain on the old emitter, under its name.
internal static class WindowRefusals
{
    private static readonly HashSet<TerminalKind> Positioned =
    [
        TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault, TerminalKind.Last, TerminalKind.LastOrDefault,
    ];

    private static readonly HashSet<TerminalKind> ReadByPosition =
        [TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Any];

    public static CoreRefusal? Of(ChainPlan plan)
    {
        OperatorKind[] links = [.. plan.Stages.Select(stage => stage.Operator)];
        var counts = links.Count(CoreWindows.Folds);
        if (counts == 0)
        {
            return null;
        }

        return counts > CoreWindows.Folded(plan.Stages).Length && !Counted(plan, links)
                ? CoreRefusal.ClosedWindow
            : plan.Terminal.Kind == TerminalKind.SequenceEqual && !links.All(CoreWindows.Folds)
                ? CoreRefusal.WindowComparison
            : plan.Root == RootKind.List && SkipsBehindAMap(links) ? CoreRefusal.MappedListSkip
            : null;
    }

    private static bool Counted(ChainPlan plan, OperatorKind[] links)
    {
        OperatorKind[] behind = [.. links.SkipWhile(CoreWindows.Open)];
        return !links.Any(CoreBarriers.Has)
            && !Positioned.Contains(plan.Terminal.Kind)
            && !(ReadByPosition.Contains(plan.Terminal.Kind) && SkipsBehindASelect(links))
            && !(plan.Root == RootKind.List && behind.Contains(OperatorKind.Skip))
            && !behind.Zip(behind.Skip(1), (first, second) =>
                CoreWindows.Cuts(first) && second == OperatorKind.Skip).Any(bounded => bounded);
    }

    private static bool SkipsBehindASelect(OperatorKind[] links) => links.Reverse()
        .TakeWhile(CoreWindows.Open).Reverse()
        .SkipWhile(kind => !OperatorTraits.Elidable(kind)).Contains(OperatorKind.Skip);

    private static bool SkipsBehindAMap(OperatorKind[] links)
    {
        OperatorKind[] ahead = [.. links.TakeWhile(CoreWindows.Open)];
        return ahead.Any(CoreWindows.Folds) && !ahead.Any(CoreWindows.Cuts) && !CoreWindows.Folds(ahead[0]);
    }
}
