using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// What System.Linq on .NET 10 holds after a link, as far as ToArray needs it: its CopyTo of a list slice that starts
// past the end of the list throws ArgumentOutOfRangeException, as in new[] { 3 }.Skip(2).Append(11).ToArray().
internal readonly record struct HeldSequence(HeldSequence.Form Shape, int Length, long Start, long Last)
{
    internal enum Form
    {
        // An array or a list as the source gave it.
        Array,
        List,

        // What Skip and Take leave of an array or a list.
        Slice,

        // A slice past the end under Append and Prepend, or as the first of one Concat: ToArray copies it.
        Items,
        Joined,

        // Anything ToArray walks, or copies without that slice.
        Walked,
    }

    private static readonly HeldSequence Empty = new(Form.Array, 0, 0, int.MaxValue);

    private static readonly HeldSequence Walked = new(Form.Walked, 0, 0, int.MaxValue);

    public static HeldSequence Source(RootKind root, int length) =>
        new(root == RootKind.Array ? Form.Array : Form.List, length, 0, int.MaxValue);

    public bool CopyThrows => Shape is Form.Items or Form.Joined;

    private bool EmptyArray => Shape == Form.Array && Length == 0;

    private bool Listed => Shape is Form.Array or Form.List or Form.Slice;

    private bool PastTheEnd => Shape == Form.Slice && Start > Length;

    public HeldSequence After(OperatorKind link, int argument, HeldSequence operand) => link switch
    {
        OperatorKind.Skip => Skipped(argument),
        OperatorKind.Take => Taken(argument),
        OperatorKind.Concat => Followed(operand),
        OperatorKind.Append or OperatorKind.Prepend =>
            PastTheEnd || Shape == Form.Items ? this with { Shape = Form.Items } : Walked,
        _ => EmptyArray ? this : Walked,
    };

    // A Skip of nothing gives an iterator back as it is; past the upper bound of a Take it gives the empty array.
    private HeldSequence Skipped(int count)
    {
        if (EmptyArray || (!Listed && count <= 0))
        {
            return this;
        }

        if (!Listed)
        {
            return Walked;
        }

        var start = Start + Math.Max(count, 0);
        return start > Last ? Empty : this with { Shape = Form.Slice, Start = start };
    }

    private HeldSequence Taken(int count)
    {
        if (count <= 0 || EmptyArray)
        {
            return Empty;
        }

        return Listed ? this with { Shape = Form.Slice, Last = Math.Min(Last, Start + count - 1) } : Walked;
    }

    // Concat gives one side back where the other is an empty array.
    private HeldSequence Followed(HeldSequence operand)
    {
        if (EmptyArray)
        {
            return operand;
        }

        if (operand.EmptyArray)
        {
            return this;
        }

        return PastTheEnd ? this with { Shape = Form.Joined } : Walked;
    }
}
