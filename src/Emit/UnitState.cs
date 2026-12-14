using System.Collections.Generic;

namespace LinqLite.Emit;

public sealed class UnitState
{
    private readonly IReadOnlyDictionary<OperatorKind, UnitKind> _transitions;
    private readonly IReadOnlyDictionary<TerminalKind, UnitAnswer> _answers;

    internal UnitState(
        UnitKind kind,
        string? referenceClass,
        IReadOnlyDictionary<OperatorKind, UnitKind> transitions,
        IReadOnlyDictionary<TerminalKind, UnitAnswer> answers)
    {
        Kind = kind;
        ReferenceClass = referenceClass;
        _transitions = transitions;
        _answers = answers;
    }

    public UnitKind Kind { get; }

    public string Name => Kind.ToString();

    public string? ReferenceClass { get; }

    public UnitState? Next(OperatorKind op) => _transitions.TryGetValue(op, out var next) ? UnitTable.Of(next) : null;

    public TerminalEmission? Answer(TerminalKind terminal) =>
        _answers.TryGetValue(terminal, out var answer) ? answer.Emission : null;

    public WalkForm Walk(TerminalKind terminal) => _answers[terminal].Walk;
}
