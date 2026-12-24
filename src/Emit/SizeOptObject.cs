using System;

namespace LinqLite.Emit;

// An object the size-optimised System.Linq builds for a link: its class, what it reads, whether a Take bounds it.
internal sealed record SizeOptObject(SizeOptKind Kind, SizeOptObject? Source, bool Bounded = false)
{
    public static SizeOptObject Root { get; } = new(SizeOptKind.Root, null);

    // Range or Repeat: an IList that is an iterator too, so a link calls its own Where and Select first.
    public static SizeOptObject Generated { get; } = new(SizeOptKind.Root, null) { Iterator = true };

    public bool Iterator { get; init; }

    public static SizeOptObject RootOf(RootKind root) => RootTraits.Generated(root) ? Generated : Root;

    public string? ReferenceClass =>
        Kind is SizeOptKind.Root or SizeOptKind.CompilerIterator ? null : Kind + "Iterator";

    public bool IsWindow => Kind is SizeOptKind.IListSkipTake or SizeOptKind.IListSkipTakeSelect;

    public bool OverWindow => IsWindow || Source is { OverWindow: true };

    // Last and ElementAt run its selector once, on the element they answer.
    public bool Defers => Kind is SizeOptKind.IEnumerableSelect or SizeOptKind.IEnumerableWhereSelect;

    // A Skip or Take moves the bounds this object, or the window under it, already has.
    public bool Narrows => IsWindow || Kind == SizeOptKind.IEnumerableSkipTake
        || (Kind == SizeOptKind.SizeOptIListSelect && Source!.IsWindow);

    // A Skip of nothing hands this object on, and the next link then meets another class.
    public bool KeptBySkip => !IsWindow
        && Kind is not (SizeOptKind.Root or SizeOptKind.IEnumerableSkipTake or SizeOptKind.CompilerIterator);

    // Whether a later link and a terminal that defers nothing cannot tell the two apart.
    public bool ReadsAs(SizeOptObject other) =>
        (Kind == other.Kind || (Defers && other.Defers)) && OverWindow == other.OverWindow;

    public SizeOptObject Next(OperatorKind op, bool toValue) => op switch
    {
        OperatorKind.Where => Filtered(),
        OperatorKind.Select => toValue ? ToValue() : ToReference(),
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new(SizeOptKind.CompilerIterator, this),
        OperatorKind.Skip or OperatorKind.Take => Cut(op == OperatorKind.Take),
        _ => throw new ArgumentOutOfRangeException(nameof(op)),
    };

    private SizeOptObject Filtered() => Kind switch
    {
        SizeOptKind.Root => new(Iterator ? SizeOptKind.IEnumerableWhere : SizeOptKind.SizeOptIListWhere, this),
        SizeOptKind.SizeOptIListWhere or SizeOptKind.IEnumerableWhere => this,
        _ => new(SizeOptKind.IEnumerableWhere, this),
    };

    // System.Linq does not call the generic virtual Select for a value result: the selectors nest.
    private SizeOptObject ToValue() => new(
        Kind is SizeOptKind.Root or SizeOptKind.IListSkipTake
            ? SizeOptKind.SizeOptIListSelect
            : SizeOptKind.IEnumerableSelect,
        this);

    private SizeOptObject ToReference() => Kind switch
    {
        SizeOptKind.Root => new(Iterator ? SizeOptKind.IEnumerableSelect : SizeOptKind.SizeOptIListSelect, this),
        SizeOptKind.IListSkipTake => new(SizeOptKind.IListSkipTakeSelect, Source),
        SizeOptKind.IEnumerableWhere => new(SizeOptKind.IEnumerableWhereSelect, Source),
        SizeOptKind.IListSkipTakeSelect => this,
        _ => Defers ? this : new(SizeOptKind.IEnumerableSelect, this),
    };

    private SizeOptObject Cut(bool bounds) => Kind switch
    {
        SizeOptKind.Root => new(SizeOptKind.IListSkipTake, this),
        SizeOptKind.IListSkipTake or SizeOptKind.IListSkipTakeSelect => this,
        SizeOptKind.SizeOptIListSelect => new(SizeOptKind.IListSkipTakeSelect, Source),
        SizeOptKind.IEnumerableSkipTake => bounds ? this with { Bounded = true } : this,
        _ => new(SizeOptKind.IEnumerableSkipTake, this, bounds),
    };
}
