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

    // The window a chain in this state walks: the state itself or the nearest source that is one.
    public UnitState? Window => Kind is UnitKind.IListSkipTake or UnitKind.IListSkipTakeSelect ? this : Source?.Window;

    public string Name => Kind
        + (Parameters.Length == 0 ? string.Empty : "(" + string.Join(",", Parameters) + ")")
        + (Source is null ? string.Empty : "[" + Source.Name + "]");

    public string? ReferenceClass => _rule.ReferenceClass(this);

    public UnitState? Next(OperatorKind op) => Edge(op)?.Next;

    public bool MayCollapse(OperatorKind op) => Edge(op) is { MayCollapse: true };

    internal UnitEdge? Edge(OperatorKind op) => _rule.Next(this, op);

    public TerminalEmission? Answer(TerminalKind terminal) => _rule.Answer(this, terminal)?.Emission;

    public WalkForm Walk(TerminalKind terminal) => _rule.Answer(this, terminal)!.Value.Walk;
}
