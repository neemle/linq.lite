using System;

namespace LinqLite.Emit;

// An object the size-optimised System.Linq builds for a link: its class, what it reads, whether a Take bounds it.
internal sealed record SizeOptObject(SizeOptKind Kind, SizeOptObject? Source, bool Bounded = false)
{
    public static SizeOptObject Root { get; } = new(SizeOptKind.Root, null);

    public static SizeOptObject Sequence { get; } = new(SizeOptKind.Sequence, null);

    public static SizeOptObject OverRange { get; } = new(SizeOptKind.Root, null) { Generator = RootKind.Range };

    public static SizeOptObject OverRepeat { get; } = new(SizeOptKind.Root, null) { Generator = RootKind.Repeat };

    public RootKind? Generator { get; init; }

    public static SizeOptObject RootOf(RootKind root) => root switch
    {
        RootKind.Range => OverRange,
        RootKind.Repeat => OverRepeat,
        RootKind.Collection => Sequence,
        _ => Root,
    };

    public string? ReferenceClass => Kind switch
    {
        SizeOptKind.Root => Generator is { } root ? root + "Iterator" : null,
        SizeOptKind.Sequence or SizeOptKind.CompilerIterator => null,
        _ => Kind + "Iterator",
    };

    public bool IsWindow => Kind is SizeOptKind.IListSkipTake or SizeOptKind.IListSkipTakeSelect && !OverMoved;

    // A Select of its own over a filtering iterator, which disposes its source at its end, ahead of the last selector.
    public bool SelectsOverAFilter => Kind == SizeOptKind.IEnumerableSelect
        && Source is { Kind: SizeOptKind.IEnumerableWhere or SizeOptKind.SizeOptIListWhere };

    public bool OverWindow => IsWindow || Source is { OverWindow: true };

    public bool Defers => Kind is SizeOptKind.IEnumerableSelect or SizeOptKind.IEnumerableWhereSelect
        or SizeOptKind.RangeSelect || OverMoved;

    public bool MovesBounds => Generator is not null || Kind == SizeOptKind.RangeSelect || OverMoved;

    private bool OverMoved => Kind == SizeOptKind.IListSkipTakeSelect && Source!.Generator is not null;

    public bool CheaplyCounted => Kind is SizeOptKind.Root or SizeOptKind.IListSkipTake
        or SizeOptKind.IListSkipTakeSelect or SizeOptKind.RangeSelect;

    public bool Narrows => IsWindow || Kind == SizeOptKind.IEnumerableSkipTake
        || (Kind == SizeOptKind.SizeOptIListSelect && Source!.IsWindow);

    public bool KeptBySkip => !IsWindow && !OverMoved
        && Kind is not (SizeOptKind.Root or SizeOptKind.Sequence or SizeOptKind.IEnumerableSkipTake
            or SizeOptKind.CompilerIterator or SizeOptKind.RangeSelect);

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

    private SizeOptKind ReferenceSelect() => Generator switch
    {
        RootKind.Range => SizeOptKind.RangeSelect,
        RootKind.Repeat => SizeOptKind.IEnumerableSelect,
        _ => SizeOptKind.SizeOptIListSelect,
    };

    private SizeOptObject Cut(bool bounds) => Kind switch
    {
        SizeOptKind.Root => Generator is null ? new(SizeOptKind.IListSkipTake, this) : this,
        SizeOptKind.IListSkipTake or SizeOptKind.IListSkipTakeSelect or SizeOptKind.RangeSelect => this,
        SizeOptKind.SizeOptIListSelect => new(SizeOptKind.IListSkipTakeSelect, Source),
        SizeOptKind.IEnumerableSkipTake => bounds ? this with { Bounded = true } : this,
        _ => new(SizeOptKind.IEnumerableSkipTake, this, bounds),
    };
}
