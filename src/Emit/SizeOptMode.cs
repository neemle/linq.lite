using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// What the generated code of a chain does while the size-optimised System.Linq is on.
internal sealed class SizeOptMode
{
    private static readonly SizeOptMode Left = new(false, false, null, []);

    // The iterators of Append, Prepend and Concat are the same classes in both libraries, and their links leave alike.
    private static readonly SizeOptMode Wrapped = new(true, false, null, []);

    private SizeOptMode(bool mirrored, bool guarded, ChainShape? terminal, IReadOnlyCollection<int> open)
    {
        Mirrored = mirrored;
        Guarded = guarded;
        Terminal = terminal;
        Open = open;
    }

    // False: every intercepted call is System.Linq's own call.
    public bool Mirrored { get; }

    // Whether a List<T> subclass leaves for System.Linq, which reads it through its enumerator.
    public bool Guarded { get; }

    // The shape of the second terminal body; null where the first one answers in both modes.
    public ChainShape? Terminal { get; }

    // The Skips that leave an empty array while the switch is off and a sequence with elements to run while it is on.
    public IReadOnlyCollection<int> Open { get; }

    public bool AsksForTypes => Terminal is { Choices: { } choices } shape && choices.AsksForTypes(shape.Plan);

    public bool ReadsTheSwitch => !Mirrored || Guarded || Terminal is not null;

    public static SizeOptMode Of(ChainShape shape) => Decided(shape) ?? Walked(shape);

    // The mode a chain has without a walk of the compact classes; null where the walk decides it.
    private static SizeOptMode? Decided(ChainShape shape)
    {
        // The call of a generated operand leaves for System.Linq, so the chain has no items to work on.
        if (shape.HasGeneratedOperands || (shape.OverGenerated && !Compacted(shape)))
        {
            return Left;
        }

        // A bare Range or Repeat is one class in both libraries, and its terminals answer it alike.
        if (shape.OverGenerated && Behind(shape).Count == 0)
        {
            return Wrapped;
        }

        if (shape.Wraps)
        {
            return WrapsARoot(shape.Plan) ? Wrapped : Left;
        }

        return shape.NamesItsCarrier || Unread(shape.Plan) ? Left : null;
    }

    private static SizeOptMode Walked(ChainShape shape) =>
        new SizeOptGrowth(shape.Plan).Grown() is { } tree ? Read(shape, tree) : Left;


    private static SizeOptMode Read(ChainShape shape, SizeOptTree tree)
    {
        var guarded = shape.Plan.Root == RootKind.List && !shape.LeavesIndexedLists;
        if (Same(shape, tree))
        {
            return new SizeOptMode(true, guarded, null, []);
        }

        if (shape.Stepped)
        {
            return Left;
        }

        int[] open = [.. Enumerable.Range(0, shape.Plan.Stages.Length).Where(stage => Opens(shape, tree, stage))];
        return new SizeOptMode(true, guarded, shape.Under(tree, open), open);
    }

    // What stands behind the Skips and Takes that move the bounds of a generated root.
    private static List<int> Behind(ChainShape shape) =>
        [.. Enumerable.Range(0, shape.Plan.Stages.Length).SkipWhile(shape.Narrows)];

    // Where and Select over a closed generated root; every other chain over one is System.Linq's own call.
    private static bool Compacted(ChainShape shape) => !shape.Wraps && shape.Plan.TypeParameters.Length == 0
        && Behind(shape).All(stage => shape.Plan.Stages[stage].Operator is OperatorKind.Where or OperatorKind.Select);

    // One item or operand on the root, answered without a test of the source's class.
    private static bool WrapsARoot(ChainPlan plan) => plan.Stages.Length == 1
        && plan.Stages[0].OperandRoot != RootKind.Collection
        && plan.Terminal.Kind is TerminalKind.Count or TerminalKind.Sum or TerminalKind.ToList;

    // Another collection, a Take(Range), a wider read, a count behind an index link: SizeOptObject has no such class.
    private static bool Unread(ChainPlan plan)
    {
        var indexed = Array.FindIndex(plan.Stages.ToArray(), stage => OperatorTraits.Indexed(stage.Operator));
        return plan.Views
            || plan.Root is RootKind.Collection or RootKind.Listed
            || plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Range)
            || (indexed >= 0 && plan.Stages.Skip(indexed).Any(stage => stage.ArgumentKind == ArgumentKind.Count));
    }

    // Where the two libraries bound a Skip by other counts, only the terminal knows whether elements are left.
    private static bool Opens(ChainShape shape, SizeOptTree tree, int stage)
    {
        if (shape.Narrows(stage) || shape.Plan.Stages[stage].Operator != OperatorKind.Skip || !shape.MayCollapse(stage))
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
        if (tree.Test is not null || tree.AsksForTypes(shape.Plan) || shape.DeadSkips.Splits)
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
        var kind when SizeOptGrowth.Defers(kind) && !shape.IsWindow => Deferred(shape) == Deferred(other),
        _ => true,
    };

    private static int Deferred(ChainShape shape) => shape.IsSkipTake ? shape.Source().Cut : shape.Cut;

    private static string Text(PartitionGroup group) => group.Window + " " + string.Join(",", group.Links);
}
