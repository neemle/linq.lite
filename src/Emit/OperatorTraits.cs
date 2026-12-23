using System.Collections.Generic;

namespace LinqLite.Emit;

public static class OperatorTraits
{
    private static readonly HashSet<OperatorKind> Filtering = [OperatorKind.Where];

    private static readonly HashSet<OperatorKind> Mapping = [OperatorKind.Select];

    public static bool Filters(OperatorKind op) => Filtering.Contains(op);

    public static bool Maps(OperatorKind op) => Mapping.Contains(op);
}
