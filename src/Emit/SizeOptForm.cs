using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace LinqLite.Emit;

// What the size-optimised System.Linq builds for a chain once the questions of SizeOptTree are answered.
internal sealed record SizeOptForm(
    SizeOptObject Built,
    int Cut,
    IReadOnlyList<PartitionGroup> Groups,
    IReadOnlyList<int> Idle,
    IReadOnlyDictionary<int, bool> ToValue,
    IReadOnlyList<int> Undecided)
{
    private static readonly HashSet<TerminalKind> AskedOfWindow =
    [
        TerminalKind.Count, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Last,
        TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    private static readonly HashSet<TerminalKind> ByPlace =
    [
        TerminalKind.Last, TerminalKind.LastOrDefault, TerminalKind.ElementAt, TerminalKind.ElementAtOrDefault,
    ];

    private static readonly Dictionary<TerminalKind, TerminalEmission> OverSkipTake = new()
    {
        { TerminalKind.Last, TerminalEmission.SkipTakeLast },
        { TerminalKind.LastOrDefault, TerminalEmission.SkipTakeLastOrDefault },
        { TerminalKind.ElementAt, TerminalEmission.SkipTakeElementAt },
        { TerminalKind.ElementAtOrDefault, TerminalEmission.SkipTakeElementAtOrDefault },
    };

    public static SizeOptForm Enumerated(ChainPlan plan) => new(
        SizeOptObject.Root, plan.Stages.Length, [], [], ImmutableDictionary<int, bool>.Empty, []);

    public static SizeOptForm Of(ChainPlan plan, IReadOnlyList<int> idle, IReadOnlyDictionary<int, bool> toValue)
    {
        var built = SizeOptObject.RootOf(plan.Root);
        var cut = 0;
        var groups = new List<PartitionGroup>();
        var undecided = new List<int>();
        foreach (var stage in Enumerable.Range(0, plan.Stages.Length).Except(idle))
        {
            var op = plan.Stages[stage].Operator;
            var known = toValue.TryGetValue(stage, out var value);
            var next = built.Next(op, value);
            if (next.MovesBounds && RootTraits.Narrows(plan, stage))
            {
                cut -= built.Kind == SizeOptKind.SizeOptIListSelect ? 1 : 0;
                built = next;
                continue;
            }

            if (plan.Stages[stage].ArgumentKind == ArgumentKind.Count)
            {
                Group(groups, stage, built, next);
            }

            if (op != OperatorKind.Select || !next.Defers || next != built)
            {
                cut = Barrier(op, next, stage);
                undecided.Clear();
            }
            else if (!known)
            {
                undecided.Add(stage);
            }

            built = next;
        }

        return new SizeOptForm(built, cut, groups, idle, toValue, undecided);
    }

    private static int Barrier(OperatorKind op, SizeOptObject next, int stage) =>
        op == OperatorKind.Select && next.Defers ? stage : stage + 1;

    public SizeOptForm Without(ChainPlan plan, IEnumerable<int> stages) => Of(plan, [.. Idle, .. stages], ToValue);

    public SizeOptForm? Deferring(ChainPlan plan) =>
        !SizeOptGrowth.Defers(plan.Terminal.Kind) || Built.IsWindow ? null
        : Built.Kind != SizeOptKind.IEnumerableSkipTake ? this
        : plan.Terminal.Kind is TerminalKind.Last or TerminalKind.LastOrDefault ? null
        : Without(plan, Groups[^1].Links);

    public UnitAnswer Answer(RootKind root, TerminalKind terminal)
    {
        if (TerminalForms.Reduces(terminal))
        {
            return Answer(root, TerminalKind.Aggregate) with { Emission = TerminalEmission.FusedReduce };
        }

        // A select behind cut Range or Repeat bounds reads one place, as the select over the root does.
        if (Built.OverMoved && ByPlace.Contains(terminal))
        {
            return RootAnswers.Mapped(terminal)!.Value;
        }

        var start = UnitTable.Start(root);
        if (Built.Kind == SizeOptKind.IListSkipTake)
        {
            return UnitTable.WindowOver(start).Cell(terminal)!.Value;
        }

        if (Built.IsWindow && AskedOfWindow.Contains(terminal))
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
            return UnitRows.Sequenced[terminal];
        }

        return terminal == TerminalKind.Count && !Built.Bounded ? TerminalEmission.SkipTakeCount
            : OverSkipTake.TryGetValue(terminal, out var asked) ? asked
            : UnitRows.Sequenced[terminal];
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
