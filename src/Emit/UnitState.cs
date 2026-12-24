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

    private string Head => Kind
        + (Parameters.Length == 0 ? string.Empty : "(" + string.Join(",", Parameters) + ")");

    internal UnitEdge? Edge(OperatorKind op) => _rule.Next(this, op) ?? op switch
    {
        OperatorKind.Append => new UnitEdge(UnitTable.WrapperOver(this, true)),
        OperatorKind.Prepend => new UnitEdge(UnitTable.WrapperOver(this, false)),
        OperatorKind.Concat => new UnitEdge(UnitTable.ConcatOver(this)),
        _ => null,
    };

    public TerminalEmission? Answer(TerminalKind terminal) => _rule.Answer(this, terminal)?.Emission;

    public WalkForm Walk(TerminalKind terminal) => _rule.Answer(this, terminal)!.Value.Walk;
}
