using System.Collections.Generic;

namespace LinqLite.Emit;

// No count moves across a link that runs the maps in front; Order and OrderDescending have no key selector.
public static class OperatorTraits
{
    private static readonly HashSet<OperatorKind> Filtering = [OperatorKind.Where, OperatorKind.WhereIndexed];

    private static readonly HashSet<OperatorKind> Mapping = [OperatorKind.Select, OperatorKind.SelectIndexed];

    private static readonly HashSet<OperatorKind> Counted =
    [
        OperatorKind.Skip, OperatorKind.Take, OperatorKind.Select, OperatorKind.SelectIndexed, OperatorKind.Index,
    ];

    private static readonly HashSet<OperatorKind> Indexing = [OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];

    private static readonly HashSet<OperatorKind> Spreading =
    [
        OperatorKind.Index, OperatorKind.Chunk, OperatorKind.Zip, OperatorKind.ZipSelector, OperatorKind.Zip3,
        OperatorKind.SelectMany, OperatorKind.SelectManyIndexed, OperatorKind.SelectManyResult,
        OperatorKind.SelectManyResultIndexed,
    ];

    private static readonly HashSet<OperatorKind> Positioned =
    [
        OperatorKind.TakeWhileIndexed, OperatorKind.SkipWhileIndexed, OperatorKind.SelectManyIndexed,
        OperatorKind.SelectManyResultIndexed,
    ];

    private static readonly Dictionary<OperatorKind, string> Named = new()
    {
        { OperatorKind.WhereIndexed, nameof(OperatorKind.Where) },
        { OperatorKind.SelectIndexed, nameof(OperatorKind.Select) },
        { OperatorKind.TakeRange, nameof(OperatorKind.Take) },
        { OperatorKind.TakeWhileIndexed, nameof(OperatorKind.TakeWhile) },
        { OperatorKind.SkipWhileIndexed, nameof(OperatorKind.SkipWhile) },
        { OperatorKind.DefaultIfEmptyValue, nameof(OperatorKind.DefaultIfEmpty) },
        { OperatorKind.SelectManyIndexed, nameof(OperatorKind.SelectMany) },
        { OperatorKind.SelectManyResult, nameof(OperatorKind.SelectMany) },
        { OperatorKind.SelectManyResultIndexed, nameof(OperatorKind.SelectMany) },
        { OperatorKind.ZipSelector, nameof(OperatorKind.Zip) },
        { OperatorKind.Zip3, nameof(OperatorKind.Zip) },
        { OperatorKind.DistinctComparer, nameof(OperatorKind.Distinct) },
        { OperatorKind.GroupByElement, nameof(OperatorKind.GroupBy) },
        { OperatorKind.GroupByResult, nameof(OperatorKind.GroupBy) },
        { OperatorKind.GroupByElementResult, nameof(OperatorKind.GroupBy) },
        { OperatorKind.OrderedSkip, nameof(OperatorKind.Skip) },
        { OperatorKind.OrderedTake, nameof(OperatorKind.Take) },
        { OperatorKind.FannedTake, nameof(OperatorKind.Take) },
    };

    public static bool Filters(OperatorKind op) => Filtering.Contains(op);

    public static bool Converts(OperatorKind op) => op is OperatorKind.Cast or OperatorKind.OfType;

    public static bool Reshapes(OperatorKind op) =>
        Maps(op) || Converts(op) || Groups(op) || Pairs(op) || Spreading.Contains(op);

    public static bool Maps(OperatorKind op) => Mapping.Contains(op);

    public static bool Elidable(OperatorKind op) => op == OperatorKind.Select;

    public static bool KeepsTheCount(OperatorKind op) => Counted.Contains(op);

    public static bool Indexed(OperatorKind op) => Indexing.Contains(op);

    public static bool TakesPosition(OperatorKind op) => Indexed(op) || Positioned.Contains(op);

    public static bool Later(OperatorKind op) => op > OperatorKind.TakeRange;

    public static bool Orders(OperatorKind op) => Refines(op) || op
        is OperatorKind.Order or OperatorKind.OrderDescending or OperatorKind.OrderBy
        or OperatorKind.OrderByDescending;

    public static bool Refines(OperatorKind op) => op is OperatorKind.ThenBy or OperatorKind.ThenByDescending;

    public static bool OrdersByKey(OperatorKind op) => Orders(op)
        && op is not (OperatorKind.Order or OperatorKind.OrderDescending);

    public static bool Groups(OperatorKind op) => GroupForm.Is(op);

    public static bool Windows(OperatorKind op) => op is OperatorKind.OrderedSkip or OperatorKind.OrderedTake;

    public static bool ReadsASecond(OperatorKind op) => op
        is OperatorKind.Except or OperatorKind.Intersect or OperatorKind.ExceptBy or OperatorKind.IntersectBy
        or OperatorKind.Union or OperatorKind.UnionBy;

    public static bool Joins(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    public static bool Pairs(OperatorKind op) => op
        is OperatorKind.Join or OperatorKind.LeftJoin or OperatorKind.GroupJoin or OperatorKind.RightJoin;

    public static bool Bars(OperatorKind op) => Filters(op) || Indexed(op) || Later(op);

    public static bool Cuts(OperatorKind op, OperatorKind count) => op == count
        || (op == OperatorKind.TakeRange && count is OperatorKind.Skip or OperatorKind.Take);

    public static string Method(OperatorKind op) => Named.TryGetValue(op, out var name) ? name : op.ToString();
}
