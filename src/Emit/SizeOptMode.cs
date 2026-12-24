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

    public bool AsksForTypes => Terminal is { Choices.AsksForTypes: true };

    public bool ReadsTheSwitch => !Mirrored || Guarded || Terminal is not null;

    public static SizeOptMode Of(ChainShape shape)
    {
        if (shape.Wraps)
        {
            return Wrapped;
        }

        if (new SizeOptGrowth(shape.Plan).Grown() is not { } tree)
        {
            return Left;
        }

        var guarded = shape.Plan.Root == RootKind.List && !shape.LeavesIndexedLists;
        if (Same(shape, tree))
        {
            return new SizeOptMode(true, guarded, null, []);
        }

        int[] open = [.. Enumerable.Range(0, shape.Plan.Stages.Length).Where(stage => Opens(shape, tree, stage))];
        return Writable(shape, tree) ? new SizeOptMode(true, guarded, shape.Under(tree, open), open) : Left;
    }

    // Where the two libraries bound a Skip by other counts, only the terminal knows whether elements are left.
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

    // The growing buffer of ToArray is an inline array, which a consumer below C# 12 cannot compile.
    private static bool Writable(ChainShape shape, SizeOptTree tree) => shape.Plan.Terminal.InlineArrays
        || tree.Forms.All(form => shape.In(form).Emission != TerminalEmission.FusedToArray);

    private static bool Same(ChainShape shape, SizeOptTree tree)
    {
        if (tree.Test is not null || shape.DeadSkips.Splits)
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
