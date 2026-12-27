using System.Linq;

namespace LinqLite.Emit.Core;

// The windows the core does not write; each keeps the chain on the old emitter, under its name.
internal static class WindowRefusals
{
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
            : terminal == TerminalKind.SequenceEqual && !links.All(CoreWindows.Folds) ? CoreRefusal.WindowComparison
            : plan.Root == RootKind.List && SkipsBehindAMap(links) ? CoreRefusal.MappedListSkip
            : null;
    }

    private static bool SkipsBehindAMap(OperatorKind[] links) =>
        links.TakeWhile(kind => !CoreWindows.Folds(kind)).Any() && !links.Any(CoreWindows.Cuts);
}
