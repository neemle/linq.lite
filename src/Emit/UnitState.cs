namespace LinqLite.Emit;

public sealed class UnitState
{
    private readonly IUnitRule _rule;

    internal UnitState(UnitKey key, IUnitRule rule)
    {
        Kind = key.Kind;
        Source = key.Source;
        Parameters = key.Parameters;
        _rule = rule;
    }

    public UnitKind Kind { get; }

    public UnitState? Source { get; }

    internal EquatableArray<UnitParameter> Parameters { get; }

    public UnitState Root => Source?.Root ?? this;

    public bool IsWrapper =>
        Kind is UnitKind.AppendPrepend1 or UnitKind.AppendPrependN or UnitKind.Concat2 or UnitKind.ConcatN;

    public bool HasWrapper => IsWrapper || Source is { HasWrapper: true };

    public bool HoldsOnlyCollections => IsRoot || (IsWrapper && Source!.HoldsOnlyCollections);

    public bool CheapCount => IsCollection || Kind switch
    {
        UnitKind.ArraySelect or UnitKind.ListSelect or UnitKind.IListSkipTakeSelect => true,
        UnitKind.ConcatN => Source!.IsCollection,
        _ => (IsWrapper || Kind == UnitKind.IteratorSelect) && Source!.CheapCount,
    };

    public bool IsCollection => IsRoot || Kind == UnitKind.IListSkipTake;

    private bool IsRoot => Kind is UnitKind.ArrayRoot or UnitKind.ListRoot;

    public UnitState? Window => Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect ? this : Source?.Window;

    public UnitState? SkipTake => Kind is UnitKind.IEnumerableSkipTake ? this : Source?.SkipTake;

    public string Name => Head
        + (Source is null ? string.Empty : "[" + Source.Name + "]");

    public string Row => Head
        + (Source is null ? string.Empty : "[" + Source.Kind + "]");

    public string? ReferenceClass => _rule.ReferenceClass(this);

    public UnitState? Next(OperatorKind op) => Edge(op)?.Next;

    public bool MayCollapse(OperatorKind op) => Edge(op) is { MayCollapse: true };

    internal bool CheaplyCounted => Kind
        is UnitKind.ArrayRoot or UnitKind.ListRoot or UnitKind.ArraySelect or UnitKind.ListSelect
        or UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect;

    private bool OverACollection => Source?.OverACollection ?? Kind
        is UnitKind.CollectionRoot or UnitKind.CollectionSelect or UnitKind.IndexedRoot or UnitKind.IndexedSelect;

    private bool Wrappable => !OverACollection && Kind != UnitKind.OpaqueSequence && Source?.Wrappable != false
        && !(Kind == UnitKind.IEnumerableSkipTake && Source!.BehindAnIndex);

    private bool BehindAnIndex => Source?.BehindAnIndex == true || Kind
        is UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence
        or UnitKind.ArrayIEnumerableSelect or UnitKind.ListIEnumerableSelect;

    private string Head => Kind
        + (Parameters.Length == 0 ? string.Empty : "(" + string.Join(",", Parameters) + ")");

    // Enumerable.Append, Prepend and Concat wrap whatever class they get, unless it is their own.
    internal UnitEdge? Edge(OperatorKind op) => op == OperatorKind.TakeRange
        ? FromTheStart()
        : _rule.Next(this, op) ?? (Wrappable ? Wrapped(op) : null);

    internal UnitEdge? Edge(LinkStep step) => !step.FromEnd ? Edge(step.Operator)
        : FromTheStart() is { } window ? new UnitEdge(UnitTable.OpaqueOver(CheaplyCounted ? window.Next : this))
        : null;

    private UnitEdge? Wrapped(OperatorKind op) => op switch
    {
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(this, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(this, false)),
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatOver(this)),
        _ => null,
    };

    private UnitEdge? FromTheStart() => !BehindAnIndex && !OverACollection
        && _rule.Next(this, OperatorKind.Take) is { } taken
            && taken.Next.Edge(OperatorKind.Skip) is { } cut
            ? new UnitEdge(cut.Next, true, taken.MayKeepSource)
            : null;

    // A reducing terminal enumerates what Aggregate enumerates, in the same walk.
    internal UnitAnswer? Cell(TerminalKind terminal) => !TerminalForms.Reduces(terminal) ? _rule.Answer(this, terminal)
        : IsRoot ? OverRoot(terminal)
        : _rule.Answer(this, TerminalKind.Aggregate) is { } fold
            ? fold with { Emission = TerminalEmission.FusedReduce }
            : null;

    // Over a bare T[] or List<T> only where the reference enumerates it too: a List<T> through its own enumerator.
    private UnitAnswer? OverRoot(TerminalKind terminal) => TerminalForms.EnumeratesRoot(terminal)
        ? new UnitAnswer(
            TerminalEmission.FusedReduce,
            Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.Enumerator)
        : null;

    public TerminalEmission? Answer(TerminalKind terminal) => Cell(terminal)?.Emission;

    public WalkForm Walk(TerminalKind terminal) => Cell(terminal)!.Value.Walk;
}
