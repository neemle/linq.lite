using System;
using System.Collections.Generic;
using System.Linq;

namespace LinqLite.Emit;

internal static class UnitRows
{
    private static readonly Dictionary<TerminalKind, UnitAnswer> NoAnswers = new();

    private static readonly Dictionary<TerminalKind, TerminalEmission> Fused = new()
    {
        { TerminalKind.Count, TerminalEmission.FusedCount },
        { TerminalKind.Sum, TerminalEmission.FusedSum },
        { TerminalKind.ToList, TerminalEmission.FusedToList },
        { TerminalKind.CountPredicate, TerminalEmission.FusedCountPredicate },
        { TerminalKind.AnyPredicate, TerminalEmission.FusedAnyPredicate },
        { TerminalKind.AllPredicate, TerminalEmission.FusedAllPredicate },
        { TerminalKind.Any, TerminalEmission.AnyFirstPass },
        { TerminalKind.First, TerminalEmission.FirstFound },
        { TerminalKind.FirstOrDefault, TerminalEmission.FirstOrDefaultFound },
        { TerminalKind.Last, TerminalEmission.LastFullScan },
        { TerminalKind.LastOrDefault, TerminalEmission.LastOrDefaultFullScan },
        { TerminalKind.FirstPredicate, TerminalEmission.FirstMatch },
        { TerminalKind.FirstOrDefaultPredicate, TerminalEmission.FirstOrDefaultMatch },
        { TerminalKind.LastPredicate, TerminalEmission.LastMatch },
        { TerminalKind.LastOrDefaultPredicate, TerminalEmission.LastOrDefaultMatch },
        { TerminalKind.Single, TerminalEmission.SingleElement },
        { TerminalKind.SingleOrDefault, TerminalEmission.SingleOrDefaultElement },
        { TerminalKind.SinglePredicate, TerminalEmission.SingleMatch },
        { TerminalKind.SingleOrDefaultPredicate, TerminalEmission.SingleOrDefaultMatch },
        { TerminalKind.ElementAt, TerminalEmission.ElementAtCounted },
        { TerminalKind.ElementAtOrDefault, TerminalEmission.ElementAtOrDefaultCounted },
        { TerminalKind.Contains, TerminalEmission.ContainsValue },
        { TerminalKind.ToArray, TerminalEmission.FusedToArray },
        { TerminalKind.Min, TerminalEmission.FusedMin },
        { TerminalKind.Max, TerminalEmission.FusedMax },
        { TerminalKind.Aggregate, TerminalEmission.FusedAggregate },
        { TerminalKind.AggregateSeed, TerminalEmission.FusedAggregateSeed },
        { TerminalKind.AggregateSelector, TerminalEmission.FusedAggregateSelector },
        { TerminalKind.ToHashSet, TerminalEmission.FusedToHashSet },
        { TerminalKind.ToDictionary, TerminalEmission.FusedToDictionary },
        { TerminalKind.ToDictionaryElements, TerminalEmission.FusedToDictionary },
        { TerminalKind.SequenceEqual, TerminalEmission.FusedSequenceEqual },
    };

    private static readonly Dictionary<TerminalKind, TerminalEmission> FusedSelect = new(Fused)
    {
        [TerminalKind.Any] = TerminalEmission.AnyCheapLength,
        [TerminalKind.Last] = TerminalEmission.LastAtEnd,
        [TerminalKind.LastOrDefault] = TerminalEmission.LastOrDefaultAtEnd,
        [TerminalKind.ElementAt] = TerminalEmission.ElementAtIndexed,
        [TerminalKind.ElementAtOrDefault] = TerminalEmission.ElementAtOrDefaultIndexed,
    };

    private static readonly Dictionary<TerminalKind, TerminalEmission> FusedWhere = new(Fused)
    {
        [TerminalKind.Last] = TerminalEmission.LastFromEnd,
        [TerminalKind.LastOrDefault] = TerminalEmission.LastOrDefaultFromEnd,
    };

    private static readonly Dictionary<TerminalKind, TerminalEmission> Opaque = new(Fused)
    {
        [TerminalKind.ToList] = TerminalEmission.GrownToList,
    };

    private static readonly Dictionary<TerminalKind, WalkForm> WhereWalks = new()
    {
        { TerminalKind.Count, WalkForm.Span },
        { TerminalKind.Sum, WalkForm.Enumerator },
        { TerminalKind.ToList, WalkForm.Span },
        { TerminalKind.CountPredicate, WalkForm.Enumerator },
        { TerminalKind.AnyPredicate, WalkForm.Enumerator },
        { TerminalKind.AllPredicate, WalkForm.Enumerator },
        { TerminalKind.Any, WalkForm.Span },
        { TerminalKind.First, WalkForm.Span },
        { TerminalKind.FirstOrDefault, WalkForm.Span },
        { TerminalKind.Last, WalkForm.Span },
        { TerminalKind.LastOrDefault, WalkForm.Span },
        { TerminalKind.FirstPredicate, WalkForm.Enumerator },
        { TerminalKind.FirstOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.LastPredicate, WalkForm.Enumerator },
        { TerminalKind.LastOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.Single, WalkForm.Enumerator },
        { TerminalKind.SingleOrDefault, WalkForm.Enumerator },
        { TerminalKind.SinglePredicate, WalkForm.Enumerator },
        { TerminalKind.SingleOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.ElementAt, WalkForm.Span },
        { TerminalKind.ElementAtOrDefault, WalkForm.Span },
        { TerminalKind.Contains, WalkForm.Enumerator },
        { TerminalKind.ToArray, WalkForm.Span },
        { TerminalKind.Min, WalkForm.Enumerator },
        { TerminalKind.Max, WalkForm.Enumerator },
        { TerminalKind.Aggregate, WalkForm.Enumerator },
        { TerminalKind.AggregateSeed, WalkForm.Enumerator },
        { TerminalKind.AggregateSelector, WalkForm.Enumerator },
        { TerminalKind.ToHashSet, WalkForm.Enumerator },
        { TerminalKind.ToDictionary, WalkForm.Enumerator },
        { TerminalKind.ToDictionaryElements, WalkForm.Enumerator },
        { TerminalKind.SequenceEqual, WalkForm.Enumerator },
    };

    private static readonly Dictionary<TerminalKind, WalkForm> WhereSelectWalks = new(WhereWalks)
    {
        [TerminalKind.Contains] = WalkForm.Span,
    };

    private static readonly Dictionary<TerminalKind, WalkForm> SelectWalks = new()
    {
        { TerminalKind.Count, WalkForm.Index },
        { TerminalKind.Sum, WalkForm.Enumerator },
        { TerminalKind.ToList, WalkForm.Span },
        { TerminalKind.CountPredicate, WalkForm.Enumerator },
        { TerminalKind.AnyPredicate, WalkForm.Enumerator },
        { TerminalKind.AllPredicate, WalkForm.Enumerator },
        { TerminalKind.Any, WalkForm.CountOnly },
        { TerminalKind.First, WalkForm.Index },
        { TerminalKind.FirstOrDefault, WalkForm.Index },
        { TerminalKind.Last, WalkForm.Index },
        { TerminalKind.LastOrDefault, WalkForm.Index },
        { TerminalKind.FirstPredicate, WalkForm.Enumerator },
        { TerminalKind.FirstOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.LastPredicate, WalkForm.Enumerator },
        { TerminalKind.LastOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.Single, WalkForm.Enumerator },
        { TerminalKind.SingleOrDefault, WalkForm.Enumerator },
        { TerminalKind.SinglePredicate, WalkForm.Enumerator },
        { TerminalKind.SingleOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.ElementAt, WalkForm.Index },
        { TerminalKind.ElementAtOrDefault, WalkForm.Index },
        { TerminalKind.Contains, WalkForm.Index },
        { TerminalKind.ToArray, WalkForm.Span },
        { TerminalKind.Min, WalkForm.Enumerator },
        { TerminalKind.Max, WalkForm.Enumerator },
        { TerminalKind.Aggregate, WalkForm.Enumerator },
        { TerminalKind.AggregateSeed, WalkForm.Enumerator },
        { TerminalKind.AggregateSelector, WalkForm.Enumerator },
        { TerminalKind.ToHashSet, WalkForm.Enumerator },
        { TerminalKind.ToDictionary, WalkForm.Enumerator },
        { TerminalKind.ToDictionaryElements, WalkForm.Enumerator },
        { TerminalKind.SequenceEqual, WalkForm.Enumerator },
    };

    private static readonly Dictionary<TerminalKind, WalkForm> EnumeratedWalks = new()
    {
        { TerminalKind.Count, WalkForm.Enumerator },
        { TerminalKind.Sum, WalkForm.Enumerator },
        { TerminalKind.ToList, WalkForm.Enumerator },
        { TerminalKind.CountPredicate, WalkForm.Enumerator },
        { TerminalKind.AnyPredicate, WalkForm.Enumerator },
        { TerminalKind.AllPredicate, WalkForm.Enumerator },
        { TerminalKind.Any, WalkForm.Enumerator },
        { TerminalKind.First, WalkForm.Enumerator },
        { TerminalKind.FirstOrDefault, WalkForm.Enumerator },
        { TerminalKind.Last, WalkForm.Enumerator },
        { TerminalKind.LastOrDefault, WalkForm.Enumerator },
        { TerminalKind.FirstPredicate, WalkForm.Enumerator },
        { TerminalKind.FirstOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.LastPredicate, WalkForm.Enumerator },
        { TerminalKind.LastOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.Single, WalkForm.Enumerator },
        { TerminalKind.SingleOrDefault, WalkForm.Enumerator },
        { TerminalKind.SinglePredicate, WalkForm.Enumerator },
        { TerminalKind.SingleOrDefaultPredicate, WalkForm.Enumerator },
        { TerminalKind.ElementAt, WalkForm.Enumerator },
        { TerminalKind.ElementAtOrDefault, WalkForm.Enumerator },
        { TerminalKind.Contains, WalkForm.Enumerator },
        { TerminalKind.ToArray, WalkForm.Enumerator },
        { TerminalKind.Min, WalkForm.Enumerator },
        { TerminalKind.Max, WalkForm.Enumerator },
        { TerminalKind.Aggregate, WalkForm.Enumerator },
        { TerminalKind.AggregateSeed, WalkForm.Enumerator },
        { TerminalKind.AggregateSelector, WalkForm.Enumerator },
        { TerminalKind.ToHashSet, WalkForm.Enumerator },
        { TerminalKind.ToDictionary, WalkForm.Enumerator },
        { TerminalKind.ToDictionaryElements, WalkForm.Enumerator },
        { TerminalKind.SequenceEqual, WalkForm.Enumerator },
    };

    // The answers of an enumerable where iterator, flat or structural: every one enumerates its source.
    public static IReadOnlyDictionary<TerminalKind, TerminalEmission> Enumerated => Fused;

    // The answers of a sequence that is only enumerated; its ToList is new List<T>(source), which grows by Add.
    public static IReadOnlyDictionary<TerminalKind, TerminalEmission> Sequenced => Opaque;

    public static IReadOnlyList<UnitRow> All { get; } =
    [
        new(
            UnitKind.ArrayRoot,
            null,
            OverArrayRoot(UnitKind.ArrayWhere, UnitKind.ArraySelect),
            NoAnswers),
        new(
            UnitKind.ArrayWhere,
            "ArrayWhereIterator",
            OverArrayRoot(UnitKind.ArrayWhere, UnitKind.ArrayWhereSelect),
            Cells(FusedWhere, OverArray)),
        new(
            UnitKind.ArraySelect,
            "ArraySelectIterator",
            OverArrayRoot(UnitKind.ArrayIEnumerableWhere, UnitKind.ArraySelect),
            Cells(FusedSelect, OverArray)),
        new(
            UnitKind.ArrayWhereSelect,
            "ArrayWhereSelectIterator",
            OverArrayRoot(UnitKind.ArrayIEnumerableWhere, UnitKind.ArrayWhereSelect),
            Cells(FusedWhere, OverArray)),
        new(
            UnitKind.ArrayIEnumerableWhere,
            "IEnumerableWhereIterator",
            OverArrayRoot(UnitKind.ArrayIEnumerableWhere, UnitKind.ArrayIEnumerableWhereSelect),
            Cells(Fused, OverArray)),
        new(
            UnitKind.ArrayIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            OverArrayRoot(UnitKind.ArrayIEnumerableWhere, UnitKind.ArrayIEnumerableWhereSelect),
            Cells(Fused, OverArray)),
        new(
            UnitKind.ListRoot,
            null,
            OverListRoot(UnitKind.ListWhere, UnitKind.ListSelect),
            NoAnswers),
        new(
            UnitKind.ListWhere,
            "ListWhereIterator",
            OverListRoot(UnitKind.ListWhere, UnitKind.ListWhereSelect),
            Cells(FusedWhere, kind => WhereWalks[kind])),
        new(
            UnitKind.ListSelect,
            "ListSelectIterator",
            OverListRoot(UnitKind.ListIEnumerableWhere, UnitKind.ListSelect),
            Cells(FusedSelect, kind => SelectWalks[kind])),
        new(
            UnitKind.ListWhereSelect,
            "ListWhereSelectIterator",
            OverListRoot(UnitKind.ListIEnumerableWhere, UnitKind.ListWhereSelect),
            Cells(FusedWhere, kind => WhereSelectWalks[kind])),
        new(
            UnitKind.ListIEnumerableWhere,
            "IEnumerableWhereIterator",
            OverListRoot(UnitKind.ListIEnumerableWhere, UnitKind.ListIEnumerableWhereSelect),
            Cells(Fused, kind => EnumeratedWalks[kind])),
        new(
            UnitKind.ListIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            OverListRoot(UnitKind.ListIEnumerableWhere, UnitKind.ListIEnumerableWhereSelect),
            Cells(Fused, kind => EnumeratedWalks[kind])),
        new(
            UnitKind.ArrayOpaqueSequence,
            null,
            OverArrayRoot(UnitKind.ArrayIEnumerableWhere, UnitKind.ArrayIEnumerableSelect),
            Cells(Opaque, OverArray)),
        new(
            UnitKind.ListOpaqueSequence,
            null,
            OverListRoot(UnitKind.ListIEnumerableWhere, UnitKind.ListIEnumerableSelect),
            Cells(Opaque, kind => EnumeratedWalks[kind])),
        new(
            UnitKind.ArrayIEnumerableSelect,
            "IEnumerableSelectIterator",
            OverArrayRoot(UnitKind.ArrayIEnumerableWhere, UnitKind.ArrayIEnumerableSelect),
            Cells(Fused, OverArray)),
        new(
            UnitKind.ListIEnumerableSelect,
            "IEnumerableSelectIterator",
            OverListRoot(UnitKind.ListIEnumerableWhere, UnitKind.ListIEnumerableSelect),
            Cells(Fused, kind => EnumeratedWalks[kind])),
    ];

    public static IReadOnlyDictionary<TerminalKind, UnitAnswer> OverAList() => Cells(
        FusedSelect, kind => SelectWalks[kind] == WalkForm.Span ? WalkForm.Index : SelectWalks[kind]);

    private static Dictionary<OperatorKind, UnitKind> OverArrayRoot(UnitKind where, UnitKind select) =>
        Links(where, select, UnitKind.ArrayOpaqueSequence);

    private static Dictionary<OperatorKind, UnitKind> OverListRoot(UnitKind where, UnitKind select) =>
        Links(where, select, UnitKind.ListOpaqueSequence);

    private static Dictionary<OperatorKind, UnitKind> Links(UnitKind where, UnitKind select, UnitKind opaque) => new()
    {
        { OperatorKind.Where, where },
        { OperatorKind.Select, select },
        { OperatorKind.WhereIndexed, opaque },
        { OperatorKind.SelectIndexed, opaque },
    };

    private static WalkForm OverArray(TerminalKind kind) => WalkForm.Array;

    private static Dictionary<TerminalKind, UnitAnswer> Cells(
        Dictionary<TerminalKind, TerminalEmission> emissions,
        Func<TerminalKind, WalkForm> walk) =>
        emissions.ToDictionary(cell => cell.Key, cell => EmissionWalks.Cell(cell.Value, walk(cell.Key)));
}
