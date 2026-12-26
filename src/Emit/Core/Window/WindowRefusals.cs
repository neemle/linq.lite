using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The windows the core does not write; each keeps the chain on the old emitter, under its name.
internal static class WindowRefusals
{
    private static readonly HashSet<TerminalKind> Bulk =
        [TerminalKind.ToArray, TerminalKind.ToList, TerminalKind.ToHashSet, TerminalKind.Contains];

    private static readonly HashSet<TerminalKind> Backward =
        [TerminalKind.LastPredicate, TerminalKind.LastOrDefaultPredicate];

    public static CoreRefusal? Of(ChainPlan plan)
    {
        OperatorKind[] links = [.. plan.Stages.Select(stage => stage.Operator)];
        var counts = links.Count(CoreWindows.Folds);
        if (counts == 0)
        {
            return null;
        }

        var terminal = plan.Terminal.Kind;
        return counts > CoreWindows.Folded(plan.Stages).Length ? CoreRefusal.ClosedWindow
            : terminal == TerminalKind.SequenceEqual ? CoreRefusal.WindowComparison
            : links.All(CoreWindows.Folds) ? Collected(terminal)
            : plan.Root == RootKind.List && SkipsBehindAMap(links) ? CoreRefusal.MappedListSkip
            : null;
    }

    private static CoreRefusal? Collected(TerminalKind terminal) =>
        Bulk.Contains(terminal) ? CoreRefusal.BulkWindow
        : Backward.Contains(terminal) ? CoreRefusal.BackwardWindow
        : null;

    private static bool SkipsBehindAMap(OperatorKind[] links) =>
        links.TakeWhile(kind => !CoreWindows.Folds(kind)).Any() && !links.Any(CoreWindows.Cuts);
}
