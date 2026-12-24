using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// What the size-optimised System.Linq builds for a chain once its open questions are answered (SizeOptTree).
internal sealed record SizeOptForm(
    SizeOptObject Built,
    int Cut,
    IReadOnlyList<PartitionGroup> Groups,
    IReadOnlyList<int> Idle,
    IReadOnlyDictionary<int, bool> ToValue)
{
    private static readonly HashSet<TerminalKind> AskedOfWindow =
    [
        TerminalKind.Count, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Last,
        TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    private static readonly Dictionary<TerminalKind, TerminalEmission> OverSkipTake = new()
    {
        { TerminalKind.Last, TerminalEmission.SkipTakeLast },
        { TerminalKind.LastOrDefault, TerminalEmission.SkipTakeLastOrDefault },
        { TerminalKind.ElementAt, TerminalEmission.SkipTakeElementAt },
        { TerminalKind.ElementAtOrDefault, TerminalEmission.SkipTakeElementAtOrDefault },
    };

    public static SizeOptForm Of(ChainPlan plan, IReadOnlyList<int> idle, IReadOnlyDictionary<int, bool> toValue)
    {
        var built = SizeOptObject.Root;
        var cut = 0;
        var groups = new List<PartitionGroup>();
        foreach (var stage in Enumerable.Range(0, plan.Stages.Length).Except(idle))
        {
            var op = plan.Stages[stage].Operator;
            var next = built.Next(op, toValue.TryGetValue(stage, out var value) && value);
            if (plan.Stages[stage].ArgumentKind == ArgumentKind.Count)
            {
                Group(groups, stage, built, next);
            }

            cut = op != OperatorKind.Select || !next.Defers ? stage + 1 : next == built ? cut : stage;
            built = next;
        }

        return new SizeOptForm(built, cut, groups, idle, toValue);
    }

    public SizeOptForm Without(ChainPlan plan, IEnumerable<int> stages) => Of(plan, [.. Idle, .. stages], ToValue);

    // Only a window or a skip-take is asked; Any, First, Contains, ToArray and ToList enumerate every other object.
    public UnitAnswer Answer(RootKind root, TerminalKind terminal)
    {
        var start = UnitTable.Start(root);
        if (Built.Kind == SizeOptKind.IListSkipTake)
        {
            return UnitTable.WindowOver(start).Cell(terminal)!.Value;
        }

        if (Built.Kind == SizeOptKind.IListSkipTakeSelect && AskedOfWindow.Contains(terminal))
        {
            return UnitTable.SelectWindowOver(start).Cell(terminal)!.Value;
        }

        var walk = root == RootKind.Array ? WalkForm.Array
            : Built.OverWindow ? WalkForm.LiveIndex
            : WalkForm.Enumerator;
        return EmissionWalks.Cell(Enumerating(terminal), walk);
    }

    private TerminalEmission Enumerating(TerminalKind terminal)
    {
        if (Built.Kind != SizeOptKind.IEnumerableSkipTake)
        {
            return UnitRows.Grown[terminal];
        }

        return terminal == TerminalKind.Count && !Built.Bounded ? TerminalEmission.SkipTakeCount
            : OverSkipTake.TryGetValue(terminal, out var asked) ? asked
            : UnitRows.Grown[terminal];
    }

    private static void Group(List<PartitionGroup> groups, int stage, SizeOptObject built, SizeOptObject next)
    {
        if (!built.Narrows)
        {
            groups.Add(new PartitionGroup(groups.Count, [stage], next.IsWindow));
            return;
        }

        groups[^1] = groups[^1] with { Links = [.. groups[^1].Links, stage] };
    }
}
