using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// Size-optimised code: after a kept count all later stay; an IList<T> may hide a List<T> subclass nothing disposes.
internal sealed class SizeOptMode
{
    private const int DisposingMajor = 11;

    private static readonly SizeOptMode Left = new(false, false, null, []);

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

    public IReadOnlyCollection<int> Kept { get; private init; } = [];

    public bool SizesItsList { get; private init; }

    public bool WalksFar { get; private init; }

    public bool Mirrored { get; }

    public bool Guarded { get; }

    public ChainShape? Terminal { get; }

    public IReadOnlyCollection<int> Open { get; }

    public bool AsksForTypes => Terminal is { Choices: { } choices } shape && choices.AsksForTypes(shape.Plan);

    public bool ReadsTheSwitch => !Mirrored || Guarded || Terminal is not null || SizesItsList || WalksFar;

    public static SizeOptMode Of(ChainShape shape) => Decided(shape) ?? Walked(shape);

    private static SizeOptMode? Decided(ChainShape shape)
    {
        if (IsBareCollection(shape.Plan) || StoredTerminal.Answers(shape.Plan))
        {
            return Wrapped;
        }

        if (OnlyItsOwnThroughAnInterface(shape.Plan))
        {
            return Left;
        }

        if (shape.Wraps)
        {
            return OverWrappers(shape);
        }

        if (shape.OverGenerated && Behind(shape).Count == 0)
        {
            return Wrapped;
        }

        return OverOnePart(shape);
    }

    private static bool OnlyItsOwnThroughAnInterface(ChainPlan plan) =>
        plan is { Root: RootKind.Listed, Stages.Length: > 0 }
        && (RunTimeRoot.Sorts(plan)
            || (plan.Terminal.LinqMajor < DisposingMajor
                && plan.Stages[0].Operator is OperatorKind.Where or OperatorKind.Select));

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

        var sized = shape.Plan.Terminal.Kind == TerminalKind.ToList
            && shape.Plan.Stages.All(PartitionGroup.Partitions);
        var far = SizeOptRange.PassesAFarRange(shape.Plan);
        return new SizeOptMode(true, GuardsAList(shape), null, []) { SizesItsList = sized, WalksFar = far };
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

        var guarded = GuardsAList(shape) || GuardsAnEmptyArray(shape);
        return Looped(shape) ? new SizeOptMode(true, guarded, null, [])
            : Sought(shape) ? Walked(shape, GuardsAList(shape))
            : Left;
    }

    private static bool Sought(ChainShape shape) => AsksOutOfOrder(shape.Plan) && shape.Upstream is null
        && !shape.Pulled && !shape.HasGeneratedOperands && SizeOptStreaming.Streams(shape.Plan)
        && !shape.NamesItsCarrier && !shape.Stepped;

    private static bool GuardsAnEmptyArray(ChainShape shape) => shape.Plan.Root == RootKind.Array
        && shape.Plan.Terminal.Kind is TerminalKind.LastPredicate or TerminalKind.LastOrDefaultPredicate
        && shape.Plan.Stages.SkipWhile(stage => stage.ArgumentKind != ArgumentKind.Delegate)
            .Any(stage => stage.ArgumentKind == ArgumentKind.Sequence);

    private static bool Untouched(ChainShape shape) => !shape.HasGeneratedOperands && !shape.OverGenerated
        && !shape.Segmented && WrapsARoot(shape.Plan);

    private static bool Looped(ChainShape shape) => shape.Upstream is null && !shape.Pulled
        && !shape.HasGeneratedOperands && SizeOptStreaming.Alike(shape.Plan);

    private static bool SameClasses(ChainShape shape) =>
        Joined(shape) && OneClass(shape) && !GrowsOverAHandedArray(shape);

    private static bool Joined(ChainShape shape) => shape.AsksParts && shape.Upstream is null && !shape.Pulled
        && !Foreign(shape.Plan) && !Unlisted(shape.Plan.Terminal);

    private static SizeOptMode Walked(ChainShape shape)
    {
        if (shape.Wraps)
        {
            return Walked(shape, false);
        }

        return new SizeOptGrowth(shape.Plan).Grown() is { } tree ? Read(shape, tree) : Left;
    }

    private static SizeOptMode Walked(ChainShape shape, bool guarded)
    {
        var parts = new SizeOptTree(SizeOptForm.Enumerated(shape.Plan));
        return new SizeOptMode(true, guarded, shape.Under(parts, [], []), []);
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

    private static int[] KeptOf(ChainShape shape, SizeOptTree tree)
    {
        var count = shape.Plan.Stages.Length;
        var first = Enumerable.Range(0, count).Where(stage => Reads(shape, tree, stage)).DefaultIfEmpty(count).First();
        return [.. Enumerable.Range(first, count - first).Where(shape.Narrows)];
    }

    private static bool Reads(ChainShape shape, SizeOptTree tree, int stage) => shape.Narrows(stage)
        && (tree.Tested.Contains(stage)
            || tree.Forms.Any(form => form.Groups.Any(group => group.Links.Contains(stage))));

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

    private static bool GrowsOverAHandedArray(ChainShape shape) => shape.OverGenerated
        && shape.Plan.Terminal.Kind == TerminalKind.ToList
        && Enumerable.Range(0, shape.Plan.Stages.Length).SkipWhile(stage => !shape.IsDelegate(stage))
            .Any(shape.IsSequence);

    private static bool Enumerated(ChainShape shape) => shape.Plan.Terminal.Kind switch
    {
        TerminalKind.Any or TerminalKind.First or TerminalKind.FirstOrDefault or TerminalKind.Contains
            or TerminalKind.ToArray => true,
        TerminalKind.ToList => shape.RunsLambdas || shape.Plan.Stages.All(stage =>
            stage.ArgumentKind != ArgumentKind.Sequence || stage.OperandRoot == RootKind.List),
        _ => false,
    };

    private static List<int> Behind(ChainShape shape) =>
        [.. Enumerable.Range(0, shape.Plan.Stages.Length).SkipWhile(shape.Narrows)];

    private static bool IsBareCollection(ChainPlan plan) =>
        plan is { Stages.Length: 0, Collection: not null, Opening: null };

    private static bool WrapsARoot(ChainPlan plan)
    {
        var kind = plan.Terminal.Kind;
        if (!IsWrapper(plan.Stages[0]) || ReadsItsOwnWay(plan)
            || plan.Stages.Any(stage => stage.OperandRoot == RootKind.Collection))
        {
            return false;
        }

        if (!plan.Stages.All(IsWrapper))
        {
            return !plan.Stages.Any(stage => PartitionGroup.Partitions(stage) || Unread(stage))
                && SizeOptStreaming.AlikeBehindAWrapper(plan);
        }

        return !Enumerating.Contains(kind)
            || (plan.Root is RootKind.Array or RootKind.List && plan.Stages.All(ReadsStorage));
    }

    private static bool ReadsItsOwnWay(ChainPlan plan) =>
        plan.Terminal.Kind == TerminalKind.ToList || AsksOutOfOrder(plan);

    // Contains by default asks appended items, and the newest of two or more operands in a row, before the source.
    private static bool AsksOutOfOrder(ChainPlan plan)
    {
        var tail = Enumerable.Reverse(plan.Stages).TakeWhile(IsWrapper).ToList();
        return plan.Terminal.Kind == TerminalKind.Contains
            && (tail.Any(stage => stage.Operator == OperatorKind.Append)
                || tail.Zip(tail.Skip(1), (later, earlier) => later.ArgumentKind == ArgumentKind.Sequence
                    && earlier.ArgumentKind == ArgumentKind.Sequence).Any(both => both));
    }

    private static bool Unread(Stage stage) => OperatorTraits.Later(stage.Operator) || stage.Origin is not null;

    private static bool IsWrapper(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence;

    private static bool ReadsStorage(Stage stage) => stage.OperandRoot is null or RootKind.Array or RootKind.List;

    private static bool Foreign(ChainPlan plan) => plan.Views
        || plan.Root is RootKind.Collection or RootKind.Listed
        || plan.Stages.Any(stage => stage.OperandRoot == RootKind.Collection);

    private static bool Unlisted(Terminal terminal) =>
        TerminalForms.CountsFromEnd(terminal) || TerminalForms.Builds(terminal.Kind);

    private static bool Modelled(ChainPlan plan) => plan.Root is not (RootKind.Collection or RootKind.Listed)
        || plan.Opening is null;

    private static bool MayBeIndexed(ChainPlan plan) =>
        plan is { Root: RootKind.Collection, Collection.IsExact: false };

    private static bool Opens(ChainShape shape, SizeOptTree tree, int stage)
    {
        if (shape.Plan.Stages[stage].Operator != OperatorKind.Skip)
        {
            return false;
        }

        if (shape.Narrows(stage))
        {
            return true;
        }

        if (!shape.MayCollapse(stage))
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
            && !other.MapsAfterTheDispose && SameEnds(shape, other);
    }

    private static bool SameEnds(ChainShape shape, ChainShape other) => shape.Plan.Terminal.Kind switch
    {
        _ when WindowTerminal.AsksAgain(other) => false,
        TerminalKind.ToArray =>
            BufferedCollection.Needed(shape) || shape.Emission != TerminalEmission.FusedToArray,
        TerminalKind.ToList when shape.Emission == TerminalEmission.WindowToList => false,
        var kind when SizeOptGrowth.Defers(kind) && !shape.IsWindow => Deferred(shape) == Deferred(other),
        _ => true,
    };

    private static int Deferred(ChainShape shape) => shape.IsSkipTake ? shape.Source().Cut : shape.Cut;

    private static string Text(PartitionGroup group) => group.Window + " " + string.Join(",", group.Links);
}
