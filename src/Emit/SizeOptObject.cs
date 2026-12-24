using System;

namespace LinqLite.Emit;

// An object the size-optimised System.Linq builds for a link: its class, what it reads, whether a Take bounds it.
internal sealed record SizeOptObject(SizeOptKind Kind, SizeOptObject? Source, bool Bounded = false)
{
    public static SizeOptObject Root { get; } = new(SizeOptKind.Root, null);

    public static SizeOptObject Sequence { get; } = new(SizeOptKind.Sequence, null);

    public string? ReferenceClass =>
        Kind is SizeOptKind.Root or SizeOptKind.Sequence or SizeOptKind.CompilerIterator ? null : Kind + "Iterator";

    public bool IsWindow => Kind is SizeOptKind.IListSkipTake or SizeOptKind.IListSkipTakeSelect;

    public bool OverWindow => IsWindow || Source is { OverWindow: true };

    public bool Defers => Kind is SizeOptKind.IEnumerableSelect or SizeOptKind.IEnumerableWhereSelect;

    public bool Narrows => IsWindow || Kind == SizeOptKind.IEnumerableSkipTake
        || (Kind == SizeOptKind.SizeOptIListSelect && Source!.IsWindow);

    public bool KeptBySkip => !IsWindow && Kind is not (SizeOptKind.Root or SizeOptKind.Sequence
        or SizeOptKind.IEnumerableSkipTake or SizeOptKind.CompilerIterator);

    public static SizeOptObject Over(RootKind root) => root == RootKind.Collection ? Sequence : Root;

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
        SizeOptKind.Root => new(SizeOptKind.SizeOptIListWhere, this),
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
        SizeOptKind.Root => new(SizeOptKind.SizeOptIListSelect, this),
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
