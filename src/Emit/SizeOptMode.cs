using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// What a chain's generated code does under the size-optimised System.Linq; after a kept count all later ones stay.
internal sealed class SizeOptMode
{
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

    public bool Mirrored { get; }

    public bool Guarded { get; }

    public ChainShape? Terminal { get; }

    public IReadOnlyCollection<int> Open { get; }

    public bool AsksForTypes => Terminal is { Choices: { } choices } shape && choices.AsksForTypes(shape.Plan);

    public bool ReadsTheSwitch => !Mirrored || Guarded || Terminal is not null;

    public static SizeOptMode Of(ChainShape shape) => Decided(shape) ?? Walked(shape);

    private static SizeOptMode? Decided(ChainShape shape)
    {
        if (IsBareCollection(shape.Plan))
        {
            return Wrapped;
        }

        if (shape.Wraps)
        {
            return OverWrappers(shape);
        }

        if (shape.OverGenerated && Behind(shape).Count == 0)
        {
            return Wrapped;
        }

        return Walkable(shape) ? null : Left;
    }

    private static bool Walkable(ChainShape shape) =>
        shape.Upstream is null && !shape.Pulled && !shape.NamesItsCarrier && !Unread(shape.Plan);

    private static SizeOptMode? OverWrappers(ChainShape shape)
    {
        if (!shape.HasGeneratedOperands && !shape.OverGenerated && WrapsARoot(shape.Plan))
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

        return Left;
    }

    private static bool SameClasses(ChainShape shape) =>
        Joined(shape) && OneClass(shape) && !GrowsOverAHandedArray(shape);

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
            return Left;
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

    private static bool WrapsARoot(ChainPlan plan) => plan.Stages.All(Adds)
        && plan.Terminal.Kind != TerminalKind.ToList
        && (!Enumerating.Contains(plan.Terminal.Kind)
            || (plan.Root is RootKind.Array or RootKind.List && plan.Stages.All(ReadsStorage)));

    private static bool Adds(Stage stage) => stage.ArgumentKind is ArgumentKind.Item or ArgumentKind.Sequence
        && stage.OperandRoot != RootKind.Collection;

    private static bool ReadsStorage(Stage stage) => stage.OperandRoot is null or RootKind.Array or RootKind.List;

    private static bool Foreign(ChainPlan plan) => plan.Views
        || plan.Root is RootKind.Collection or RootKind.Listed
        || plan.Stages.Any(stage => stage.OperandRoot == RootKind.Collection);

    private static bool Unlisted(Terminal terminal) =>
        TerminalForms.CountsFromEnd(terminal) || TerminalForms.Builds(terminal.Kind);

    private static bool Unread(ChainPlan plan)
    {
        var indexed = Array.FindIndex(plan.Stages.ToArray(), stage => OperatorTraits.Indexed(stage.Operator));
        return plan.Views
            || !Modelled(plan)
            || Unlisted(plan.Terminal)
            || plan.Stages.Any(stage => stage.ArgumentKind == ArgumentKind.Range)
            || (indexed >= 0 && plan.Stages.Skip(indexed).Any(stage => stage.ArgumentKind == ArgumentKind.Count));
    }

    private static bool Modelled(ChainPlan plan) => plan.Root is not (RootKind.Collection or RootKind.Listed)
        || plan is { Root: RootKind.Collection, Opening: null };

    private static bool MayBeIndexed(ChainPlan plan) =>
        plan is { Root: RootKind.Collection, Collection.IsExact: false };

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
