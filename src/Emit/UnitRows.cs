using System.Collections.Generic;

namespace LinqLite.Emit;

internal static class UnitRows
{
    private static readonly Dictionary<TerminalKind, TerminalEmission> NoAnswers = new();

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
    };

    private static readonly Dictionary<TerminalKind, TerminalEmission> FusedSelect = new(Fused)
    {
        [TerminalKind.Any] = TerminalEmission.AnyCheapLength,
        [TerminalKind.Last] = TerminalEmission.LastAtEnd,
        [TerminalKind.LastOrDefault] = TerminalEmission.LastOrDefaultAtEnd,
    };

    private static readonly Dictionary<TerminalKind, TerminalEmission> FusedWhere = new(Fused)
    {
        [TerminalKind.Last] = TerminalEmission.LastFromEnd,
        [TerminalKind.LastOrDefault] = TerminalEmission.LastOrDefaultFromEnd,
    };

    private static readonly Dictionary<TerminalKind, WalkForm> NoWalks = new();

    private static readonly Dictionary<TerminalKind, WalkForm> Spans = new()
    {
        { TerminalKind.Count, WalkForm.Span },
        { TerminalKind.ToList, WalkForm.Span },
    };

    private static readonly Dictionary<TerminalKind, WalkForm> SpansWhere = new(Spans)
    {
        { TerminalKind.Any, WalkForm.Span },
        { TerminalKind.First, WalkForm.Span },
        { TerminalKind.FirstOrDefault, WalkForm.Span },
        { TerminalKind.Last, WalkForm.Span },
        { TerminalKind.LastOrDefault, WalkForm.Span },
    };

    public static IReadOnlyList<UnitState> All { get; } =
    [
        new(
            UnitKind.ArrayRoot,
            null,
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayWhere },
                { OperatorKind.Select, UnitKind.ArraySelect },
            },
            NoAnswers,
            NoWalks),
        new(
            UnitKind.ArrayWhere,
            "ArrayWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayWhere },
                { OperatorKind.Select, UnitKind.ArrayWhereSelect },
            },
            FusedWhere,
            NoWalks),
        new(
            UnitKind.ArraySelect,
            "ArraySelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArraySelect },
            },
            FusedSelect,
            NoWalks),
        new(
            UnitKind.ArrayWhereSelect,
            "ArrayWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayWhereSelect },
            },
            FusedWhere,
            NoWalks),
        new(
            UnitKind.ArrayIEnumerableWhere,
            "IEnumerableWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayIEnumerableWhereSelect },
            },
            Fused,
            NoWalks),
        new(
            UnitKind.ArrayIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayIEnumerableWhereSelect },
            },
            Fused,
            NoWalks),
        new(
            UnitKind.ListRoot,
            null,
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListWhere },
                { OperatorKind.Select, UnitKind.ListSelect },
            },
            NoAnswers,
            NoWalks),
        new(
            UnitKind.ListWhere,
            "ListWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListWhere },
                { OperatorKind.Select, UnitKind.ListWhereSelect },
            },
            FusedWhere,
            SpansWhere),
        new(
            UnitKind.ListSelect,
            "ListSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListSelect },
            },
            FusedSelect,
            Spans),
        new(
            UnitKind.ListWhereSelect,
            "ListWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListWhereSelect },
            },
            FusedWhere,
            SpansWhere),
        new(
            UnitKind.ListIEnumerableWhere,
            "IEnumerableWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListIEnumerableWhereSelect },
            },
            Fused,
            Spans),
        new(
            UnitKind.ListIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListIEnumerableWhereSelect },
            },
            Fused,
            Spans),
    ];
}
