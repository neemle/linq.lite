using System.Linq;

namespace LinqLite.Emit;

// What the generated code of a chain does while the size-optimised System.Linq is on.
internal sealed class SizeOptMode
{
    private SizeOptMode(bool mirrored, bool guarded, ChainShape? terminal)
    {
        Mirrored = mirrored;
        Guarded = guarded;
        Terminal = terminal;
    }

    // False: every intercepted call is System.Linq's own call.
    public bool Mirrored { get; }

    // Whether a List<T> subclass leaves for System.Linq, which reads it through its enumerator.
    public bool Guarded { get; }

    // The shape of the second terminal body; null where the first one answers in both modes.
    public ChainShape? Terminal { get; }

    public bool AsksForTypes => Terminal is { Choices.AsksForTypes: true };

    public bool ReadsTheSwitch => !Mirrored || Guarded || Terminal is not null;

    public static SizeOptMode Of(ChainShape shape)
    {
        if (shape.Wraps || shape.HasCounts)
        {
            return new SizeOptMode(false, false, null);
        }

        if (new SizeOptGrowth(shape.Plan).Grown() is not { } tree)
        {
            return new SizeOptMode(false, false, null);
        }

        var guarded = shape.Plan.Root == RootKind.List && !shape.LeavesIndexedLists;
        return Same(shape, tree) ? new SizeOptMode(true, guarded, null)
            : Writable(shape, tree) ? new SizeOptMode(true, guarded, shape.Under(tree))
            : new SizeOptMode(false, false, null);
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
