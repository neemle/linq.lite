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

    // The System.Linq method a link is written as: an index overload has the name of its form.
    public static string Method(OperatorKind op) =>
        !Indexed(op) ? op.ToString() : Filters(op) ? nameof(OperatorKind.Where) : nameof(OperatorKind.Select);
}
