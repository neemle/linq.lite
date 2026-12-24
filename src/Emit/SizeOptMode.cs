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

    // The counts over a generated root the second body reads: while the switch is on the call moves no bound for them.
    public IReadOnlyCollection<int> Kept { get; private init; } = [];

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
        // A bare array or list reads the same way in both libraries, and so do the four terminals over it.
        if (IsBareCollection(shape.Plan) || StoredTerminal.Answers(shape.Plan))
        {
            return Wrapped;
        }

        if (shape.Wraps)
        {
            return OverWrappers(shape);
        }

        // A bare Range or Repeat is one class in both libraries, and its terminals answer it alike.
        if (shape.OverGenerated && Behind(shape).Count == 0)
        {
            return Wrapped;
        }

        return OverOnePart(shape);
    }

    // A source or terminal with no form and a wider read have no compact class; null leaves it to their walk.
    private static SizeOptMode? OverOnePart(ChainShape shape)
    {
        if (shape.Upstream is not null || shape.Pulled || Unlisted(shape.Plan.Terminal)
            || shape.Plan.Stages.Any(Unread))
        {
            return Left;
        }

        if (shape.Ranged)
        {
            return ReadRange(shape);
        }

        if (shape.Plan.Views)
        {
            return SizeOptStreaming.AlikeOverAWiderRead(shape.Plan) ? Wrapped : Left;
        }

        return Modelled(shape.Plan) ? null : Left;
    }

    private static SizeOptMode ReadRange(ChainShape shape)
    {
        if (!SizeOptRange.Alike(shape.Plan))
        {
            return Left;
        }

        return shape.Plan.Stages.All(PartitionGroup.Partitions)
            ? Wrapped
            : new SizeOptMode(true, GuardsAList(shape), null, []);
    }

    private static bool GuardsAList(ChainShape shape) =>
        shape.Plan.Root == RootKind.List && !shape.LeavesIndexedLists;

    private static SizeOptMode? OverWrappers(ChainShape shape)
    {
        if (Untouched(shape))
        {
            return Wrapped;
        }

        if (SameClasses(shape))
        {
            if (Enumerated(shape))
            {
                return shape.NamesItsCarrier || shape.Stepped ? Left : null;
            }

            if (shape.Plan.Terminal.Kind != TerminalKind.ToList)
            {
                return Wrapped;
            }
        }

        return Looped(shape) ? new SizeOptMode(true, GuardsAList(shape), null, []) : Left;
    }

    // The call of a generated operand leaves for System.Linq, so the chain has no items to work on.
    private static bool Untouched(ChainShape shape) => !shape.HasGeneratedOperands && !shape.OverGenerated
        && !shape.Segmented && WrapsARoot(shape.Plan);

    // A loop over every element of a wrapped array or list calls the lambdas alike in both libraries.
    private static bool Looped(ChainShape shape) => shape.Upstream is null && !shape.Pulled
        && !shape.HasGeneratedOperands && SizeOptStreaming.Alike(shape.Plan);

    private static bool SameClasses(ChainShape shape) =>
        Joined(shape) && OneClass(shape) && !GrowsOverAHandedArray(shape);

    // Wrappers made over the root at the call, over sources and a terminal SizeOptObject has a class for.
    private static bool Joined(ChainShape shape) => shape.AsksParts && shape.Upstream is null && !shape.Pulled
        && !Foreign(shape.Plan) && !Unlisted(shape.Plan.Terminal);

    private static SizeOptMode Walked(ChainShape shape)
    {
        if (shape.Wraps)
        {
            var parts = new SizeOptTree(SizeOptForm.Enumerated(shape.Plan));
            return new SizeOptMode(true, false, shape.Under(parts, [], []), []);
        }

        return new SizeOptGrowth(shape.Plan).Grown() is { } tree ? Read(shape, tree) : Left;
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
        int[] kept = KeptOf(shape, tree);
        return new SizeOptMode(true, guarded, shape.Under(tree, open, kept), open) { Kept = kept };
    }

    // Every count from the first one a form reads: a later one moved at the call would be applied before it.
    private static int[] KeptOf(ChainShape shape, SizeOptTree tree)
    {
        var count = shape.Plan.Stages.Length;
        var first = Enumerable.Range(0, count).Where(stage => Reads(shape, tree, stage)).DefaultIfEmpty(count).First();
        return [.. Enumerable.Range(first, count - first).Where(shape.Narrows)];
    }

    private static bool Reads(ChainShape shape, SizeOptTree tree, int stage) => shape.Narrows(stage)
        && (tree.Tested.Contains(stage)
            || tree.Forms.Any(form => form.Groups.Any(group => group.Links.Contains(stage))));

    // Every link of this wrapped chain builds the same class in both libraries, so only a terminal can tell them apart.
    private static bool OneClass(ChainShape shape) => Enumerable.Range(0, shape.Plan.Stages.Length)
        .All(stage => shape.Plan.Stages[stage].ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence
            || (shape.OverGenerated && Unchanged(shape, stage)));

    private static bool Unchanged(ChainShape shape, int stage)
    {
        var link = shape.Plan.Stages[stage];
        return shape.Narrows(stage) || link.Operator == OperatorKind.Where
            || (link.Operator == OperatorKind.Select && shape.Plan.Root == RootKind.Range
                && stage < shape.FirstWrapper && ValueTypes.Known(link.ResultElementType) == false);
    }

    // Over a root of count 0 a Where or a Select of the chain hands on its empty array, where the library has made an
    // iterator: Concat would then be the operand itself, and ToList would not grow.
    private static bool GrowsOverAHandedArray(ChainShape shape) => shape.OverGenerated
        && shape.Plan.Terminal.Kind == TerminalKind.ToList
        && Enumerable.Range(0, shape.Plan.Stages.Length).SkipWhile(stage => !shape.IsDelegate(stage))
            .Any(shape.IsSequence);

    // Under the switch these terminals enumerate a wrapper. A Concat of an empty array may hand on an ICollection,
    // whose ToList has its exact Capacity; the call goes back for that array where the chain has a lambda.
    private static bool Enumerated(ChainShape shape) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.Any or TerminalKind.First or TerminalKind.FirstOrDefault or TerminalKind.Contains
            or TerminalKind.ToArray => true,
        TerminalKind.ToList => shape.RunsLambdas || shape.Plan.Stages.All(stage =>
            stage.ArgumentKind != ArgumentKind.Sequence || stage.OperandRoot == RootKind.List),
        _ => false,
    };

    // What stands behind the Skips and Takes that move the bounds of a generated root.
    private static List<int> Behind(ChainShape shape) =>
        [.. Enumerable.Range(0, shape.Plan.Stages.Length).SkipWhile(shape.Narrows)];

    private static bool IsBareCollection(ChainPlan plan) =>
        plan is { Stages.Length: 0, Collection: not null, Opening: null };

    // A wrapper reads no switch; a Where over one is the same class too, and only ToList differs.
    private static bool WrapsARoot(ChainPlan plan)
    {
        var kind = plan.Terminal.Kind;
        if (!IsWrapper(plan.Stages[0]) || kind == TerminalKind.ToList
            || plan.Stages.Any(stage => stage.OperandRoot == RootKind.Collection))
        {
            return false;
        }

        // A skip-take over a wrapper asks the wrapper itself, which the compact library is not read for.
        if (!plan.Stages.All(IsWrapper))
        {
            return !plan.Stages.Any(stage => PartitionGroup.Partitions(stage) || Unread(stage))
                && SizeOptStreaming.AlikeBehindAWrapper(plan);
        }

        return !Enumerating.Contains(kind)
            || (plan.Root is RootKind.Array or RootKind.List && plan.Stages.All(ReadsStorage));
    }

    // A later operator, a TakeLast and a SkipLast have no compact class that was read.
    private static bool Unread(Stage stage) => OperatorTraits.Later(stage.Operator) || stage.Origin is not null;

    private static bool IsWrapper(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence;

    private static bool ReadsStorage(Stage stage) => stage.OperandRoot is null or RootKind.Array or RootKind.List;

    // Another collection, as the root or as an operand, or a wider read.
    private static bool Foreign(ChainPlan plan) => plan.Views
        || plan.Root is RootKind.Collection or RootKind.Listed
        || plan.Stages.Any(stage => stage.OperandRoot == RootKind.Collection);

    // A position from the end and a built collection: no form of the compact library reads them.
    private static bool Unlisted(Terminal terminal) =>
        TerminalForms.CountsFromEnd(terminal) || TerminalForms.Builds(terminal.Kind);

    private static bool Modelled(ChainPlan plan) => plan.Root is not (RootKind.Collection or RootKind.Listed)
        || plan.Opening is null;

    private static bool MayBeIndexed(ChainPlan plan) =>
        plan is { Root: RootKind.Collection, Collection.IsExact: false };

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
