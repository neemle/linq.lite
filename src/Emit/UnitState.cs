using System.Collections.Generic;

namespace LinqLite.Emit;

public sealed class UnitState
{
    private readonly IReadOnlyDictionary<OperatorKind, UnitKind> _transitions;
    private readonly IReadOnlyDictionary<TerminalKind, TerminalEmission> _answers;
    private readonly IReadOnlyDictionary<TerminalKind, WalkForm> _walks;

    internal UnitState(
        UnitKind kind,
        string? referenceClass,
        IReadOnlyDictionary<OperatorKind, UnitKind> transitions,
        IReadOnlyDictionary<TerminalKind, TerminalEmission> answers,
        IReadOnlyDictionary<TerminalKind, WalkForm> walks)
    {
        Kind = kind;
        ReferenceClass = referenceClass;
        _transitions = transitions;
        _answers = answers;
        _walks = walks;
    }

    public UnitKind Kind { get; }

    public string Name => Kind.ToString();

    public string? ReferenceClass { get; }

    public UnitState? Next(OperatorKind op) => _transitions.TryGetValue(op, out var next) ? UnitTable.Of(next) : null;

    public TerminalEmission? Answer(TerminalKind terminal) =>
        _answers.TryGetValue(terminal, out var emission) ? emission : null;

    public WalkForm Walk(TerminalKind terminal) =>
        _walks.TryGetValue(terminal, out var walk) ? walk : WalkForm.Enumerator;
}
