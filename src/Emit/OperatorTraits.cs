using System.Collections.Generic;

namespace LinqLite.Emit;

public static class OperatorTraits
{
    private static readonly HashSet<OperatorKind> Filtering = [OperatorKind.Where, OperatorKind.WhereIndexed];

    private static readonly HashSet<OperatorKind> Mapping = [OperatorKind.Select, OperatorKind.SelectIndexed];

    private static readonly HashSet<OperatorKind> Indexing = [OperatorKind.WhereIndexed, OperatorKind.SelectIndexed];

    public static bool Filters(OperatorKind op) => Filtering.Contains(op);

    public static bool Maps(OperatorKind op) => Mapping.Contains(op);

    public static bool Indexed(OperatorKind op) => Indexing.Contains(op);

    public static bool Joins(OperatorKind op) =>
        op is OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat;

    // A link no count is moved across: every element it is given runs the maps in front of it.
    public static bool Bars(OperatorKind op) => Filters(op) || Indexed(op);

    public static bool Cuts(OperatorKind op, OperatorKind count) => op == count
        || (op == OperatorKind.TakeRange && count is OperatorKind.Skip or OperatorKind.Take);

    public static string Method(OperatorKind op) =>
        op == OperatorKind.TakeRange ? nameof(OperatorKind.Take)
        : !Indexed(op) ? op.ToString()
        : Filters(op) ? nameof(OperatorKind.Where)
        : nameof(OperatorKind.Select);
}
