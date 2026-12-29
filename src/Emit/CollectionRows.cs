using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

// The states over a collection walked by its enumerator, and over the IList<T> that a subclass of it may be.
internal static class CollectionRows
{
    private static readonly Dictionary<TerminalKind, TerminalEmission> ByPlace = new()
    {
        { TerminalKind.First, TerminalEmission.FirstFound },
        { TerminalKind.FirstOrDefault, TerminalEmission.FirstOrDefaultFound },
        { TerminalKind.Last, TerminalEmission.LastAtEnd },
        { TerminalKind.LastOrDefault, TerminalEmission.LastOrDefaultAtEnd },
        { TerminalKind.ElementAt, TerminalEmission.ListedElementAt },
        { TerminalKind.ElementAtOrDefault, TerminalEmission.ElementAtOrDefaultIndexed },
        { TerminalKind.LastPredicate, TerminalEmission.ListedLastMatch },
        { TerminalKind.LastOrDefaultPredicate, TerminalEmission.ListedLastOrDefaultMatch },
    };

    public static IReadOnlyList<UnitRow> All { get; } =
    [
        new(UnitKind.CollectionRoot, null, Links(UnitKind.CollectionSelect), Enumerated(_ => null)),
        new(
            UnitKind.CollectionSelect,
            "IEnumerableSelectIterator",
            Links(UnitKind.CollectionSelect),
            Enumerated(_ => null)),
        new(UnitKind.IndexedRoot, null, Links(UnitKind.IndexedSelect), Enumerated(Placed)),
        new(UnitKind.IndexedSelect, "IListSelectIterator", Links(UnitKind.IndexedSelect), UnitRows.OverAList()),
    ];

    private static Dictionary<OperatorKind, UnitKind> Links(UnitKind select) => new()
    {
        { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
        { OperatorKind.Select, select },
        { OperatorKind.WhereIndexed, UnitKind.ListOpaqueSequence },
        { OperatorKind.SelectIndexed, UnitKind.ListOpaqueSequence },
    };

    private static UnitAnswer? Placed(TerminalKind kind) =>
        ByPlace.TryGetValue(kind, out var emission) ? EmissionWalks.Cell(emission, WalkForm.Index) : null;

    private static Dictionary<TerminalKind, UnitAnswer> Enumerated(Func<TerminalKind, UnitAnswer?> placed) =>
        UnitRows.Enumerated.ToDictionary(
            cell => cell.Key,
            cell => placed(cell.Key) ?? EmissionWalks.Cell(cell.Value, WalkForm.Enumerator));
}
