using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit.Core;

// The windows the core does not write, each under its name: where System.Linq's answer is not a counted walk.
internal static class WindowRefusals
{
    private static readonly HashSet<TerminalKind> Positioned =
        [TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault];

    private static readonly HashSet<TerminalKind> Ended = [TerminalKind.Last, TerminalKind.LastOrDefault];

    private static readonly HashSet<TerminalKind> ReadByPosition =
        [TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Any];

    private static readonly HashSet<TerminalKind> ReadFromSpan =
        [TerminalKind.ToArray, TerminalKind.ToList, TerminalKind.Contains, TerminalKind.Count];

    public static CoreRefusal? Of(ChainPlan plan)
    {
        OperatorKind[] links = [.. plan.Stages.Select(stage => stage.Operator)];
        var counts = links.Count(CoreWindows.Folds);
        if (counts == 0)
        {
            return null;
        }

        var folded = CoreWindows.Folded(plan.Stages).Length;
        return counts > folded && !Counted(plan, links) ? CoreRefusal.ClosedWindow
            : plan.Terminal.Kind == TerminalKind.SequenceEqual && folded > 0 && !links.All(CoreWindows.Folds)
                ? CoreRefusal.WindowComparison
            : plan.Root == RootKind.List && SkipsBehindAMap(links) ? CoreRefusal.MappedListSkip
            : null;
    }

    private static bool Counted(ChainPlan plan, OperatorKind[] links)
    {
        var terminal = plan.Terminal.Kind;
        OperatorKind[] behind = [.. links.SkipWhile(CoreWindows.Open)];
        return !links.Any(CoreBarriers.Has)
            && !Positioned.Contains(terminal)
            && (!Ended.Contains(terminal) || EndsOnAWalk(behind))
            && !(ReadByPosition.Contains(terminal) && SkipsBehindASelect(links))
            && !(plan.Root == RootKind.List && DropsToTheSpan(terminal, links, behind));
    }

    private static bool EndsOnAWalk(OperatorKind[] behind) =>
        behind.Any(CoreWindows.Cuts) && !behind.Any(OperatorTraits.Elidable);

    private static bool DropsToTheSpan(TerminalKind terminal, OperatorKind[] links, OperatorKind[] behind)
    {
        if (links[0] != OperatorKind.Where || !behind.Contains(OperatorKind.Skip))
        {
            return false;
        }

        var asked = ReadByPosition.Contains(terminal);
        var filtered = behind.SkipWhile(kind => kind != OperatorKind.Skip)
            .TakeWhile(kind => !CoreWindows.Cuts(kind)).Contains(OperatorKind.Where);
        return behind.Any(CoreWindows.Cuts) ? asked && filtered : asked || ReadFromSpan.Contains(terminal);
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
