using System.Collections.Generic;

namespace LinqLite.Emit;

internal sealed class IteratorSelectRule : IUnitRule
{
    private static readonly Dictionary<TerminalKind, TerminalEmission> Asked = new()
    {
        { TerminalKind.Any, TerminalEmission.IteratorSelectAny },
        { TerminalKind.First, TerminalEmission.IteratorSelectFirst },
        { TerminalKind.FirstOrDefault, TerminalEmission.IteratorSelectFirstOrDefault },
        { TerminalKind.ElementAt, TerminalEmission.IteratorSelectElementAt },
        { TerminalKind.ElementAtOrDefault, TerminalEmission.IteratorSelectElementAtOrDefault },
        { TerminalKind.Last, TerminalEmission.IteratorSelectLast },
        { TerminalKind.LastOrDefault, TerminalEmission.IteratorSelectLastOrDefault },
    };

    public string? ReferenceClass(UnitState state) => "IteratorSelectIterator";

    public UnitEdge? Next(UnitState state, OperatorKind op) => op switch
    {
        OperatorKind.Select => new UnitEdge(state),
        OperatorKind.Where => new UnitEdge(UnitTable.WhereOver(state)),
        OperatorKind.WhereIndexed or OperatorKind.SelectIndexed => new UnitEdge(UnitTable.OpaqueOver(state)),
        OperatorKind.Skip or OperatorKind.Take when state.Source!.Edge(op) is { } edge => Wrapped(edge),
        _ => null,
    };

    public UnitAnswer? Answer(UnitState state, TerminalKind terminal)
    {
        var source = state.Source!;
        if (state.HasWrapper && !state.SkipsAWrapper)
        {
            return EmissionWalks.Past(state, terminal);
        }

        if (source.Kind == UnitKind.RepeatRoot)
        {
            return RootAnswers.Mapped(terminal);
        }

        if (Asked.TryGetValue(terminal, out var asked))
        {
            return EmissionWalks.Cell(asked, source.Walk(terminal));
        }

        return UnitRows.Enumerated.TryGetValue(terminal, out var emission)
            ? EmissionWalks.Cell(emission, source.Walk(TerminalKind.Sum))
            : null;
    }

    private static UnitEdge Wrapped(UnitEdge edge) =>
        new(UnitTable.IteratorSelectOver(edge.Next), edge.MayCollapse, edge.MayKeepSource, edge.SplitsAnswers);
}
