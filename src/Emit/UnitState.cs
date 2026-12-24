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

    // DefaultIfEmpty and Reverse answer through their source's terminals, so no link is read behind them.
    internal bool IsComposed => Kind is UnitKind.DefaultedSequence or UnitKind.ReversedSequence;

    public bool IsWrapper =>
        Kind is UnitKind.AppendPrepend1 or UnitKind.AppendPrependN or UnitKind.Concat2 or UnitKind.ConcatN;

    // An index form reads a wrapper as it reads any source, so none stands behind it.
    public bool HasWrapper => IsWrapper || (Kind != UnitKind.OpaqueSequence && Source is { HasWrapper: true });

    public bool IsOpen => Source is { } source && (source.Kind == UnitKind.OpaqueSequence || source.IsOpen);

    public bool HoldsOnlyCollections => IsRoot || (IsWrapper && Source!.HoldsOnlyCollections);

    public bool CheapCount => IsCollection || Kind switch
    {
        UnitKind.ArraySelect or UnitKind.ListSelect or UnitKind.RangeSelect or UnitKind.IListSkipTakeSelect => true,
        UnitKind.ConcatN => Source!.IsCollection,
        _ => (IsWrapper || Kind == UnitKind.IteratorSelect) && Source!.CheapCount,
    };

    public bool IsCollection => IsRoot || Kind == UnitKind.IListSkipTake;

    // A bare Range or Repeat is an ICollection and an IList in the reference, as an array and a list are.
    private bool IsRoot => Kind
        is UnitKind.ArrayRoot or UnitKind.ListRoot or UnitKind.RangeRoot or UnitKind.RepeatRoot;

    private bool OverGenerated => Root.Kind is UnitKind.RangeRoot or UnitKind.RangeSelect or UnitKind.RepeatRoot;

    public UnitState? Window => Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect ? this : Source?.Window;

    public UnitState? SkipTake => Kind is UnitKind.IEnumerableSkipTake ? this : Source?.SkipTake;

    // A skip-take over Append, Prepend or Concat, which the reference asks the wrapper through.
    public bool SkipsAWrapper => SkipTake is { Source.HasWrapper: true };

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

    internal bool OverACollection => Source?.OverACollection ?? Kind
        is UnitKind.CollectionRoot or UnitKind.CollectionSelect or UnitKind.IndexedRoot or UnitKind.IndexedSelect;

    private bool Wrappable => !OverACollection && Kind != UnitKind.OpaqueSequence && Source?.Wrappable != false
        && !SkipsAWrapper
        && !(Kind == UnitKind.IEnumerableSkipTake && Source!.BehindAnIndex);

    internal bool BehindAnIndex => Source?.BehindAnIndex == true || Kind
        is UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence
        or UnitKind.ArrayIEnumerableSelect or UnitKind.ListIEnumerableSelect;

    private string Head => Kind
        + (Parameters.Length == 0 ? string.Empty : "(" + string.Join(",", Parameters) + ")");

    internal UnitEdge? Edge(OperatorKind op) => op == OperatorKind.TakeRange
        ? FromTheStart()
        : _rule.Next(this, op) ?? (Wrappable ? Wrapped(op) : null);

    internal UnitEdge? Edge(LinkStep step) => step.Viewed
        ? UnitTable.Viewed(this)?.Edge(step with { Viewed = false })
        : OperatorTraits.Later(step.Operator) ? LaterEdges.Of(this, step.Operator)
        : !step.FromEnd ? Edge(step.Operator)
        : FromTheStart() is { } window ? new UnitEdge(UnitTable.RangedOver(CheaplyCounted ? window.Next : this))
        : null;

    private UnitEdge? Wrapped(OperatorKind op) => op switch
    {
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(this, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(this, false)),
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatOver(this)),
        _ => null,
    };

    private UnitEdge? FromTheStart() => !OverGenerated && !OverACollection && !HasWrapper
        && _rule.Next(this, OperatorKind.Take) is { } taken
            && taken.Next.Edge(OperatorKind.Skip) is { } cut
            ? new UnitEdge(cut.Next, true, taken.MayKeepSource)
            : null;

    internal UnitAnswer? Cell(TerminalKind terminal) => !TerminalForms.Reduces(terminal) ? _rule.Answer(this, terminal)
        : IsRoot ? OverRoot(terminal)
        : _rule.Answer(this, TerminalKind.Aggregate) is { } fold
            ? fold with { Emission = TerminalEmission.FusedReduce }
            : null;

    private UnitAnswer? OverRoot(TerminalKind terminal) => TerminalForms.EnumeratesRoot(terminal)
        ? new UnitAnswer(
            TerminalEmission.FusedReduce,
            Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.Enumerator)
        : null;

    public TerminalEmission? Answer(TerminalKind terminal) => Cell(terminal)?.Emission;

    public WalkForm Walk(TerminalKind terminal) => Cell(terminal)?.Walk ?? OpaqueRule.Walk(this);
}
