using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal sealed record PlanRoot(RootKind Kind, ITypeSymbol Element)
{
    private const string ListMetadataName = "System.Collections.Generic.List`1";

    public static PlanRoot? Of(ITypeSymbol? type, Compilation compilation) => type switch
    {
        IArrayTypeSymbol { IsSZArray: true } array => new PlanRoot(RootKind.Array, array.ElementType),
        INamedTypeSymbol { TypeArguments.Length: 1 } named when IsList(named, compilation) =>
            new PlanRoot(RootKind.List, named.TypeArguments[0]),
        _ => null,
    };

    private static bool IsList(INamedTypeSymbol type, Compilation compilation) =>
        SymbolEqualityComparer.Default.Equals(type.OriginalDefinition,
            compilation.GetTypeByMetadataName(ListMetadataName));
}
