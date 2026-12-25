using System.Collections.Generic;

namespace LinqLite.Emit;

// The later operators that have a rule in the unit table; a chain with any other one is System.Linq's.
public static class LaterOperators
{
    private static readonly HashSet<OperatorKind> Ruled =
    [
        OperatorKind.TakeWhile, OperatorKind.TakeWhileIndexed, OperatorKind.SkipWhile, OperatorKind.SkipWhileIndexed,
        OperatorKind.Index, OperatorKind.Zip, OperatorKind.TakeLast, OperatorKind.SkipLast,
        OperatorKind.SelectMany, OperatorKind.SelectManyIndexed,
        OperatorKind.Distinct, OperatorKind.Chunk,
        OperatorKind.DefaultIfEmpty, OperatorKind.DefaultIfEmptyValue, OperatorKind.Reverse,
        OperatorKind.Except, OperatorKind.Intersect, OperatorKind.ExceptBy, OperatorKind.IntersectBy,
        OperatorKind.DistinctBy, OperatorKind.ZipSelector, OperatorKind.Zip3, OperatorKind.SelectManyResult,
        OperatorKind.SelectManyResultIndexed, OperatorKind.Join, OperatorKind.LeftJoin, OperatorKind.GroupJoin,
        OperatorKind.RightJoin, OperatorKind.Union, OperatorKind.UnionBy, OperatorKind.DistinctComparer,
        OperatorKind.Order, OperatorKind.OrderDescending, OperatorKind.OrderBy, OperatorKind.OrderByDescending,
        OperatorKind.ThenBy, OperatorKind.ThenByDescending,
        OperatorKind.OrderedSkip, OperatorKind.OrderedTake,
        OperatorKind.GroupBy, OperatorKind.GroupByElement, OperatorKind.GroupByResult,
        OperatorKind.GroupByElementResult, OperatorKind.FannedTake,
    ];

    public static bool First(OperatorKind op) => !OperatorTraits.Later(op);

    public static bool Offered(OperatorKind op) => !OperatorTraits.Later(op) || Ruled.Contains(op);
}
