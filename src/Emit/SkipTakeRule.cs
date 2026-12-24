using System.Collections.Generic;

namespace LinqLite.Emit;

// Skip and Take over a source with no length: the reference's IEnumerableSkipTakeIterator, bounded behind a Take.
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

    // A count behind an index link and behind a wrapper has no state.
    public static UnitEdge? Over(UnitState source, OperatorKind op) => source.HasWrapper && source.BehindAnIndex
        ? null
        : Counted(source, op);

    private static UnitEdge? Counted(UnitState source, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(UnitTable.SkipTakeOver(source, false), false, true, true),
        OperatorKind.Take => new UnitEdge(UnitTable.SkipTakeOver(source, true), true),
        _ => null,
    };

    public static UnitEdge? OverSequence(UnitState sequence, OperatorKind op) => op == OperatorKind.Skip
        ? new UnitEdge(UnitTable.SkipTakeOver(sequence, false))
        : Over(sequence, op);

    public string? ReferenceClass(UnitState state) => "IEnumerableSkipTakeIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Skip => new UnitEdge(state, Bounded(state)),
        OperatorKind.Take => new UnitEdge(UnitTable.SkipTakeOver(state.Source!, true), true),
        OperatorKind.Where when !state.SkipsAWrapper => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.Select when !KeepsItsSource(state) => new UnitEdge(UnitTable.IteratorSelectOver(state)),
        _ => null,
    };

    // A Skip of nothing over a wrapper returns the wrapper, which a link written behind the Skip is not held for.
    public static bool KeepsItsSource(UnitState state) => state.SkipsAWrapper && !Bounded(state.SkipTake!);

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal)
    {
        if (Asked(state, terminal) is { } asked)
        {
            var named = terminal == TerminalKind.Count ? TerminalKind.Count : TerminalKind.ElementAt;
            return EmissionWalks.Cell(asked, Walked(state, named));
        }

        var found = Scanned.TryGetValue(terminal, out var emission)
            || UnitRows.Enumerated.TryGetValue(terminal, out emission);
        return found ? EmissionWalks.Cell(emission, Walked(state, TerminalKind.Sum)) : null;
    }

    // A wrapper is walked part by part: its root by index or by enumerator, whatever its own terminals do.
    private static WalkForm Walked(UnitState state, TerminalKind named) => !state.Source!.HasWrapper
        ? state.Source.Walk(named)
        : state.Root.Kind == UnitKind.ArrayRoot ? WalkForm.Array : WalkForm.Enumerator;

    private static TerminalEmission? Asked(UnitState state, TerminalKind terminal) =>
        (terminal != TerminalKind.Count || !Bounded(state)) && OverSource.TryGetValue(terminal, out var asked)
            ? asked
            : null;
}
