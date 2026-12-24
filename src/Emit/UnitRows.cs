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
    };

    // The answers of an enumerable where iterator, flat or structural: every one enumerates its source.
    public static IReadOnlyDictionary<TerminalKind, TerminalEmission> Enumerated => Fused;

    public static IReadOnlyList<UnitRow> All { get; } =
    [
        new(
            UnitKind.ArrayRoot,
            null,
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayWhere },
                { OperatorKind.Select, UnitKind.ArraySelect },
            },
            NoAnswers),
        new(
            UnitKind.ArrayWhere,
            "ArrayWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayWhere },
                { OperatorKind.Select, UnitKind.ArrayWhereSelect },
            },
            Cells(FusedWhere, OverArray)),
        new(
            UnitKind.ArraySelect,
            "ArraySelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArraySelect },
            },
            Cells(FusedSelect, OverArray)),
        new(
            UnitKind.ArrayWhereSelect,
            "ArrayWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayWhereSelect },
            },
            Cells(FusedWhere, OverArray)),
        new(
            UnitKind.ArrayIEnumerableWhere,
            "IEnumerableWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayIEnumerableWhereSelect },
            },
            Cells(Fused, OverArray)),
        new(
            UnitKind.ArrayIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayIEnumerableWhereSelect },
            },
            Cells(Fused, OverArray)),
        new(
            UnitKind.ListRoot,
            null,
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListWhere },
                { OperatorKind.Select, UnitKind.ListSelect },
            },
            NoAnswers),
        new(
            UnitKind.ListWhere,
            "ListWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListWhere },
                { OperatorKind.Select, UnitKind.ListWhereSelect },
            },
            Cells(FusedWhere, kind => WhereWalks[kind])),
        new(
            UnitKind.ListSelect,
            "ListSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListSelect },
            },
            Cells(FusedSelect, kind => SelectWalks[kind])),
        new(
            UnitKind.ListWhereSelect,
            "ListWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListWhereSelect },
            },
            Cells(FusedWhere, kind => WhereSelectWalks[kind])),
        new(
            UnitKind.ListIEnumerableWhere,
            "IEnumerableWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListIEnumerableWhereSelect },
            },
            Cells(Fused, kind => EnumeratedWalks[kind])),
        new(
            UnitKind.ListIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListIEnumerableWhereSelect },
            },
            Cells(Fused, kind => EnumeratedWalks[kind])),
    ];

    private static WalkForm OverArray(TerminalKind kind) => WalkForm.Array;

    private static Dictionary<TerminalKind, UnitAnswer> Cells(
        Dictionary<TerminalKind, TerminalEmission> emissions,
        Func<TerminalKind, WalkForm> walk) =>
        emissions.ToDictionary(cell => cell.Key, cell => EmissionWalks.Cell(cell.Value, walk(cell.Key)));
}
