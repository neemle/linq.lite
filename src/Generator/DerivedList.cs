using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A class derived from List<T>: a list where System.Linq asks `is List<T>`, an IList<T> where it asks the exact type.
internal static class DerivedList
{
    public static PlanRoot Of(ITypeSymbol element, LinqCall? first, bool own) => first?.Operator switch
    {
        OperatorKind.Where or OperatorKind.Select or OperatorKind.Skip or OperatorKind.Take =>
            new PlanRoot(RootKind.List, element) { Derived = true },
        _ => new PlanRoot(
            RootKind.Listed,
            element,
            own ? CollectionRoot.OwnList : CollectionRoot.DerivedList,
            [element],
            []),
    };

    public static bool EnumeratesAsAList(INamedTypeSymbol type, INamedTypeSymbol list)
    {
        var sequence = list.AllInterfaces.First(implemented => implemented.OriginalDefinition.SpecialType
            == SpecialType.System_Collections_Generic_IEnumerable_T);
        var method = sequence.GetMembers("GetEnumerator").Single();
        return SymbolEqualityComparer.Default.Equals(
            type.FindImplementationForInterfaceMember(method)?.ContainingType, list);
    }
}
