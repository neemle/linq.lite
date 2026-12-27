using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The windows the core does not write; each keeps the chain on the old emitter, under its name.
internal static class WindowRefusals
{
    // System.Linq answers these behind a count without running the filter as a walk would.
    private static readonly HashSet<TerminalKind> Positioned =
    [
        TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault, TerminalKind.Last, TerminalKind.LastOrDefault,
    ];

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

    // A count behind a filter is a counter. Not where a Skip follows a Take, which may answer without the filter,
    // nor behind a Skip over a list, which System.Linq drops at zero, and with it the check for a changed list.
    private static bool Counted(ChainPlan plan, OperatorKind[] links)
    {
        OperatorKind[] behind = [.. links.SkipWhile(CoreWindows.Open)];
        return !links.Any(CoreBarriers.Has)
            && !Positioned.Contains(plan.Terminal.Kind)
            && !(plan.Root == RootKind.List && behind.Contains(OperatorKind.Skip))
            && !behind.Zip(behind.Skip(1), (first, second) =>
                CoreWindows.Cuts(first) && second == OperatorKind.Skip).Any(bounded => bounded);
    }

    private static bool SkipsBehindAMap(OperatorKind[] links)
    {
        OperatorKind[] ahead = [.. links.TakeWhile(CoreWindows.Open)];
        return ahead.Any(CoreWindows.Folds) && !ahead.Any(CoreWindows.Cuts) && !CoreWindows.Folds(ahead[0]);
    }
}
