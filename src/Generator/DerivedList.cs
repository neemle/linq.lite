using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A class derived from List<T>: a list where System.Linq asks `is List<T>`, an IList<T> where it asks the exact type.
internal static class DerivedList
{
    public static PlanRoot Of(ITypeSymbol element, LinqCall? first) => first?.Operator switch
    {
        OperatorKind.Where or OperatorKind.Select or OperatorKind.Skip or OperatorKind.Take =>
            new PlanRoot(RootKind.List, element),
        _ => new PlanRoot(RootKind.Listed, element, CollectionRoot.DerivedList, [element], []),
    };
}
