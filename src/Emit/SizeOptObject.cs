using System;

namespace LinqLite.Emit;

// An object the size-optimised System.Linq builds for a link: its class, what it reads, whether a Take bounds it.
internal sealed record SizeOptObject(SizeOptKind Kind, SizeOptObject? Source, bool Bounded = false)
{
    public static SizeOptObject Root { get; } = new(SizeOptKind.Root, null);

    // Range and Repeat are each an IList that is an iterator too, so a link calls its own Where and Select first.
    public static SizeOptObject OverRange { get; } = new(SizeOptKind.Root, null) { Generator = RootKind.Range };

    public static SizeOptObject OverRepeat { get; } = new(SizeOptKind.Root, null) { Generator = RootKind.Repeat };

    public RootKind? Generator { get; init; }

    public static SizeOptObject RootOf(RootKind root) => root switch
    {
        RootKind.Range => OverRange,
        RootKind.Repeat => OverRepeat,
        _ => Root,
    };

    public string? ReferenceClass => Kind switch
    {
        SizeOptKind.Root => Generator is { } root ? root + "Iterator" : null,
        SizeOptKind.CompilerIterator => null,
        _ => Kind + "Iterator",
    };

    public bool IsWindow => Kind is SizeOptKind.IListSkipTake or SizeOptKind.IListSkipTakeSelect && !OverMoved;

    public bool OverWindow => IsWindow || Source is { OverWindow: true };

    // Last and ElementAt run its selector once, on the element they answer.
    public bool Defers => Kind is SizeOptKind.IEnumerableSelect or SizeOptKind.IEnumerableWhereSelect
        or SizeOptKind.RangeSelect || OverMoved;

    // Its Skip and Take are the narrowing the call does: a generated root, the select of Range, a window over a root.
    public bool MovesBounds => Generator is not null || Kind == SizeOptKind.RangeSelect || OverMoved;

    // The window of a value select over a generated root: its two indices are the bounds the call has moved.
    private bool OverMoved => Kind == SizeOptKind.IListSkipTakeSelect && Source!.Generator is not null;

    // Its length is asked without enumerating it: no selector and no predicate runs.
    public bool CheaplyCounted => Kind is SizeOptKind.Root or SizeOptKind.IListSkipTake
        or SizeOptKind.IListSkipTakeSelect or SizeOptKind.RangeSelect;

    // A Skip or Take moves the bounds this object, or the window under it, already has.
    public bool Narrows => IsWindow || Kind == SizeOptKind.IEnumerableSkipTake
        || (Kind == SizeOptKind.SizeOptIListSelect && Source!.IsWindow);

    // A Skip of nothing hands this object on, and the next link then meets another class.
    public bool KeptBySkip => !IsWindow && !OverMoved
        && Kind is not (SizeOptKind.Root or SizeOptKind.IEnumerableSkipTake or SizeOptKind.CompilerIterator
            or SizeOptKind.RangeSelect);

    // Whether a later link and a terminal that defers nothing cannot tell the two apart.
    public bool ReadsAs(SizeOptObject other) =>
        (Kind == other.Kind || (Defers && other.Defers && CheaplyCounted == other.CheaplyCounted))
        && OverWindow == other.OverWindow;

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
        SizeOptKind.Root => new(Generator is null ? SizeOptKind.SizeOptIListWhere : SizeOptKind.IEnumerableWhere, this),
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
        SizeOptKind.Root => new(ReferenceSelect(), this),
        SizeOptKind.IListSkipTake => new(SizeOptKind.IListSkipTakeSelect, Source),
        SizeOptKind.IEnumerableWhere => new(SizeOptKind.IEnumerableWhereSelect, Source),
        SizeOptKind.IListSkipTakeSelect => this,
        _ => Defers ? this : new(SizeOptKind.IEnumerableSelect, this),
    };

    // Range has a Select of its own that keeps the bounds; Repeat has the one of every iterator.
    private SizeOptKind ReferenceSelect() => Generator switch
    {
        RootKind.Range => SizeOptKind.RangeSelect,
        RootKind.Repeat => SizeOptKind.IEnumerableSelect,
        _ => SizeOptKind.SizeOptIListSelect,
    };

    // A generated root and the select Range made over it move their own bounds and stay what they are.
    private SizeOptObject Cut(bool bounds) => Kind switch
    {
        SizeOptKind.Root => Generator is null ? new(SizeOptKind.IListSkipTake, this) : this,
        SizeOptKind.IListSkipTake or SizeOptKind.IListSkipTakeSelect or SizeOptKind.RangeSelect => this,
        SizeOptKind.SizeOptIListSelect => new(SizeOptKind.IListSkipTakeSelect, Source),
        SizeOptKind.IEnumerableSkipTake => bounds ? this with { Bounded = true } : this,
        _ => new(SizeOptKind.IEnumerableSkipTake, this, bounds),
    };
}
