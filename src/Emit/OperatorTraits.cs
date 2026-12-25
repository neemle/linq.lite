using System.Collections.Generic;

namespace LinqLite.Emit;

public static class OperatorTraits
{
    private static readonly HashSet<OperatorKind> Filtering = [OperatorKind.Where, OperatorKind.WhereIndexed];

    private static readonly HashSet<OperatorKind> Mapping = [OperatorKind.Select, OperatorKind.SelectIndexed];

    // Behind a partition these hand on each element they are given; its own Skip and Take are in its counter.
    private static readonly HashSet<OperatorKind> Counted =
    [
        OperatorKind.Skip, OperatorKind.Take, OperatorKind.Select, OperatorKind.SelectIndexed, OperatorKind.Index,
    ];

    private static readonly HashSet<OperatorKind> Indexing = [OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];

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
    };

    public static bool Filters(OperatorKind op) => Filtering.Contains(op);

    public static bool Maps(OperatorKind op) => Mapping.Contains(op);

    public static bool KeepsTheCount(OperatorKind op) => Counted.Contains(op);

    public static bool Indexed(OperatorKind op) => Indexing.Contains(op);

    public static bool TakesPosition(OperatorKind op) => Indexed(op) || Positioned.Contains(op);

    public static bool Later(OperatorKind op) => op > OperatorKind.TakeRange;

    // A link that sorts the elements it is given, and the ThenBy that adds a key to that sort.
    public static bool Orders(OperatorKind op) => Refines(op) || op
        is OperatorKind.Order or OperatorKind.OrderDescending or OperatorKind.OrderBy
        or OperatorKind.OrderByDescending;

    public static bool Refines(OperatorKind op) => op is OperatorKind.ThenBy or OperatorKind.ThenByDescending;

    // A Skip or a Take of the ordered iterator, which narrows the ranks the sort has to give.
    public static bool Windows(OperatorKind op) => op is OperatorKind.OrderedSkip or OperatorKind.OrderedTake;

    public static bool ReadsASecond(OperatorKind op) => op
        is OperatorKind.Except or OperatorKind.Intersect or OperatorKind.ExceptBy or OperatorKind.IntersectBy
        or OperatorKind.Union or OperatorKind.UnionBy;

    public static bool Joins(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    // A link no count is moved across: every element it is given runs the maps in front of it.
    public static bool Bars(OperatorKind op) => Filters(op) || Indexed(op) || Later(op);

    public static bool Cuts(OperatorKind op, OperatorKind count) => op == count
        || (op == OperatorKind.TakeRange && count is OperatorKind.Skip or OperatorKind.Take);

    public static string Method(OperatorKind op) => Named.TryGetValue(op, out var name) ? name : op.ToString();
}
