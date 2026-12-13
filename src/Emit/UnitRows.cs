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
            NoAnswers),
        new(
            UnitKind.ArrayWhere,
            "ArrayWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayWhere },
                { OperatorKind.Select, UnitKind.ArrayWhereSelect },
            },
            Fused),
        new(
            UnitKind.ArraySelect,
            "ArraySelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArraySelect },
            },
            Fused),
        new(
            UnitKind.ArrayWhereSelect,
            "ArrayWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayWhereSelect },
            },
            Fused),
        new(
            UnitKind.ArrayIEnumerableWhere,
            "IEnumerableWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayIEnumerableWhereSelect },
            },
            Fused),
        new(
            UnitKind.ArrayIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ArrayIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ArrayIEnumerableWhereSelect },
            },
            Fused),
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
            Fused),
        new(
            UnitKind.ListSelect,
            "ListSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListSelect },
            },
            Fused),
        new(
            UnitKind.ListWhereSelect,
            "ListWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListWhereSelect },
            },
            Fused),
        new(
            UnitKind.ListIEnumerableWhere,
            "IEnumerableWhereIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListIEnumerableWhereSelect },
            },
            Fused),
        new(
            UnitKind.ListIEnumerableWhereSelect,
            "IEnumerableWhereSelectIterator",
            new Dictionary<OperatorKind, UnitKind>
            {
                { OperatorKind.Where, UnitKind.ListIEnumerableWhere },
                { OperatorKind.Select, UnitKind.ListIEnumerableWhereSelect },
            },
            Fused),
    ];
}
