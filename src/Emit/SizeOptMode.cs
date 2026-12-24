using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// What the generated code of a chain does while the size-optimised System.Linq is on.
internal sealed class SizeOptMode
{
    private static readonly SizeOptMode Left = new(false, false, null, []);

    private static readonly SizeOptMode Unchanged = new(true, false, null, []);

    private static readonly HashSet<TerminalKind> Enumerating =
    [
        TerminalKind.Any, TerminalKind.First, TerminalKind.FirstOrDefault, TerminalKind.Contains, TerminalKind.ToArray,
    ];

    private SizeOptMode(bool mirrored, bool guarded, ChainShape? terminal, IReadOnlyCollection<int> open)
    {
        Mirrored = mirrored;
        Guarded = guarded;
        Terminal = terminal;
        Open = open;
    }

    public bool Mirrored { get; }

    public bool Guarded { get; }

    public ChainShape? Terminal { get; }

    public IReadOnlyCollection<int> Open { get; }

    public bool AsksForTypes => Terminal is { Choices: { } choices } shape && choices.AsksForTypes(shape.Plan);

    public bool ReadsTheSwitch => !Mirrored || Guarded || Terminal is not null;

    public static SizeOptMode Of(ChainShape shape)
    {
        if (IsBareCollection(shape.Plan))
        {
            return Unchanged;
        }

        if (shape.Wraps)
        {
            return Wrapping(shape);
        }

        return shape.Upstream is null && !shape.Pulled ? OfOnePart(shape) : Left;
    }

    private static SizeOptMode Wrapping(ChainShape shape)
    {
        if (WrapsARoot(shape.Plan))
        {
            return Unchanged;
        }

        return shape.Upstream is null && !shape.Pulled && SizeOptStreaming.Alike(shape.Plan)
            ? new SizeOptMode(true, shape.Plan.Root == RootKind.List && !shape.LeavesIndexedLists, null, [])
            : Left;
    }

    private static SizeOptMode OfOnePart(ChainShape shape) => shape.Ranged ? ReadRange(shape) : Followed(shape);

    private static SizeOptMode Followed(ChainShape shape)
    {
        if (shape.Plan.Views)
        {
            return SizeOptStreaming.AlikeOverAWiderRead(shape.Plan) ? Unchanged : Left;
        }

        return Modelled(shape.Plan) && new SizeOptGrowth(shape.Plan).Grown() is { } tree ? Read(shape, tree) : Left;
    }

    private static SizeOptMode Read(ChainShape shape, SizeOptTree tree)
    {
        var guarded = (shape.Plan.Root == RootKind.List && !shape.LeavesIndexedLists) || MayBeIndexed(shape.Plan);
        if (Same(shape, tree))
        {
            return new SizeOptMode(true, guarded, null, []);
        }

        if (shape.Stepped)
        {
            return SizeOptStreaming.Alike(shape.Plan) ? new SizeOptMode(true, guarded, null, []) : Left;
        }

        int[] open = [.. Enumerable.Range(0, shape.Plan.Stages.Length).Where(stage => Opens(shape, tree, stage))];
        return new SizeOptMode(true, guarded, shape.Under(tree, open), open);
    }

    private static SizeOptMode ReadRange(ChainShape shape)
    {
        if (!SizeOptRange.Alike(shape.Plan))
        {
            return Left;
        }

        return shape.Plan.Stages.All(PartitionGroup.Partitions)
            ? Unchanged
            : new SizeOptMode(true, shape.Plan.Root == RootKind.List && !shape.LeavesIndexedLists, null, []);
    }

    private static bool IsBareCollection(ChainPlan plan) =>
        plan is { Stages.Length: 0, Collection: not null, Opening: null };

    // A wrapper reads no switch; a Where, a Skip or a Take over one is the same class too, and only ToList differs.
    private static bool WrapsARoot(ChainPlan plan)
    {
        var kind = plan.Terminal.Kind;
        if (!IsWrapper(plan.Stages[0]) || kind == TerminalKind.ToList
            || plan.Stages.Any(stage => stage.OperandRoot == RootKind.Collection))
        {
            return false;
        }

        if (!plan.Stages.All(IsWrapper))
        {
            return SizeOptStreaming.AlikeBehindAWrapper(plan);
        }

        return !Enumerating.Contains(kind)
            || (plan.Root is RootKind.Array or RootKind.List && plan.Stages.All(ReadsStorage));
    }

    private static bool IsWrapper(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence;

    private static bool ReadsStorage(Stage stage) => stage.OperandRoot is null or RootKind.Array or RootKind.List;

    private static bool Modelled(ChainPlan plan) => plan.Root is RootKind.Array or RootKind.List
        || plan is { Root: RootKind.Collection or RootKind.Listed, Opening: null };

    private static bool MayBeIndexed(ChainPlan plan) =>
        plan is { Root: RootKind.Collection, Collection.IsExact: false };

    private static bool Opens(ChainShape shape, SizeOptTree tree, int stage)
    {
        if (shape.Plan.Stages[stage].Operator != OperatorKind.Skip || !shape.MayCollapse(stage))
        {
            return false;
        }

        var group = shape.GroupOf(stage);
        return tree.Forms
            .Select(form => form.Groups.FirstOrDefault(one => one.Links.Contains(stage)))
            .Any(own => own is { Window: false } && (group.Window || !Earlier(own).SequenceEqual(Earlier(group))));

        IEnumerable<int> Earlier(PartitionGroup counts) => counts.Links.Where(link => link < stage);
    }

    private static bool Same(ChainShape shape, SizeOptTree tree)
    {
        if (tree.Test is not null || tree.AsksForTypes(shape.Plan) || shape.DeadSkips is not { Splits: false })
        {
            return false;
        }

        var other = shape.In(tree.Forms.Single());
        return other.Emission == shape.Emission && other.Walk == shape.Walk
            && other.Groups.Select(Text).SequenceEqual(shape.Groups.Select(Text))
            && SameEnds(shape, other);
    }

    private static bool SameEnds(ChainShape shape, ChainShape other) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.ToArray =>
            BufferedCollection.Needed(shape) || shape.Emission != TerminalEmission.FusedToArray,
        TerminalKind.ToList when shape.Emission == TerminalEmission.WindowToList => false,
        var kind when SizeOptGrowth.Defers(kind) && !shape.IsWindow => Deferred(shape) == Deferred(other),
        _ => true,
    };

    private static int Deferred(ChainShape shape) => shape.IsSkipTake ? shape.Source().Cut : shape.Cut;

    private static string Text(PartitionGroup group) => group.Window + " " + string.Join(",", group.Links);
}
