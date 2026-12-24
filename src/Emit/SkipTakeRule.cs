using System.Collections.Generic;

namespace LinqLite.Emit;

// Skip and Take over a where class: the reference's IEnumerableSkipTakeIterator, bounded once a Take is in it.
internal sealed class SkipTakeRule : IUnitRule
{
    private static readonly Dictionary<TerminalKind, TerminalEmission> OverSource = new()
    {
        { TerminalKind.Count, TerminalEmission.SkipTakeCount },
        { TerminalKind.Any, TerminalEmission.SkipTakeAny },
        { TerminalKind.First, TerminalEmission.SkipTakeFirst },
        { TerminalKind.FirstOrDefault, TerminalEmission.SkipTakeFirstOrDefault },
        { TerminalKind.ElementAt, TerminalEmission.SkipTakeElementAt },
        { TerminalKind.ElementAtOrDefault, TerminalEmission.SkipTakeElementAtOrDefault },
    };

    private static readonly Dictionary<TerminalKind, TerminalEmission> Scanned = new()
    {
        { TerminalKind.Last, TerminalEmission.SkipTakeLast },
        { TerminalKind.LastOrDefault, TerminalEmission.SkipTakeLastOrDefault },
    };

    public static UnitParameter[] Parameters(bool bounded) => bounded ? [new UnitParameter("bounded", 1)] : [];

    public static bool Bounded(UnitState state) => state.Parameters.Length > 0;

    public static UnitEdge? Over(UnitState source, OperatorKind op) => op switch
    {
        OperatorKind.Skip => Skipped(source, ReturnsItself(source.Kind)),
        OperatorKind.Take => new UnitEdge(UnitTable.SkipTakeOver(source, true), true),
        _ => null,
    };

    private static UnitEdge Skipped(UnitState source, bool keeps) =>
        new(UnitTable.SkipTakeOver(source, false), false, keeps, keeps);

    private static bool ReturnsItself(UnitKind source) =>
        source is not (UnitKind.ArrayOpaqueSequence or UnitKind.ListOpaqueSequence);

    public string? ReferenceClass(UnitState state) => "IEnumerableSkipTakeIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(state, Bounded(state)),
        OperatorKind.Take => new UnitEdge(UnitTable.SkipTakeOver(state.Source!, true), true),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Select => new UnitEdge(UnitTable.IteratorSelectOver(state)),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal)
    {
        var source = state.Source!;
        if (Asked(state, terminal) is { } asked)
        {
            var named = terminal == TerminalKind.Count ? TerminalKind.Count : TerminalKind.ElementAt;
            return EmissionWalks.Cell(asked, source.Walk(named));
        }

        var found = Scanned.TryGetValue(terminal, out var emission)
            || UnitRows.Enumerated.TryGetValue(terminal, out emission);
        return found ? EmissionWalks.Cell(emission, source.Walk(TerminalKind.Sum)) : null;
    }

    private static TerminalEmission? Asked(UnitState state, TerminalKind terminal) =>
        (terminal != TerminalKind.Count || !Bounded(state)) && OverSource.TryGetValue(terminal, out var asked)
            ? asked
            : null;
}
