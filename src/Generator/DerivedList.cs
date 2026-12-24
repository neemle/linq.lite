using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A class derived from List<T>: a list where System.Linq asks `is List<T>`, an IList<T> where it asks the exact type.
internal static class DerivedList
{
    private static readonly CollectionRoot Listed = new(
        "global::System.Collections.Generic.List<" + CollectionRoot.ElementMark + ">",
        string.Empty,
        CollectionWalk.Interface,
        "Count",
        true,
        true);

    public static PlanRoot? Of(ITypeSymbol element, LinqCall? first) => first?.Operator switch
    {
        OperatorKind.Append or OperatorKind.Prepend or OperatorKind.Concat => null,
        OperatorKind.Where or OperatorKind.Select or OperatorKind.Skip or OperatorKind.Take =>
            new PlanRoot(RootKind.List, element),
        _ => new PlanRoot(RootKind.Listed, element, Listed, [element], []),
    };
}
