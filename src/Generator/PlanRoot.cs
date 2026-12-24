using System.Collections.Generic;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal sealed record PlanRoot(
    RootKind Kind,
    ITypeSymbol Element,
    CollectionRoot? Collection = null,
    IReadOnlyList<ITypeSymbol>? Written = null,
    IReadOnlyList<ITypeSymbol>? Others = null,
    SourceCall? Opening = null)
{
    private const string ListMetadataName = "System.Collections.Generic.List`1";

    public static PlanRoot? Of(ITypeSymbol? type, Compilation compilation) => type switch
    {
        IArrayTypeSymbol { IsSZArray: true } array => new PlanRoot(RootKind.Array, array.ElementType),
        INamedTypeSymbol { TypeArguments.Length: 1 } named when IsList(named, compilation) =>
            new PlanRoot(RootKind.List, named.TypeArguments[0]),
        _ => null,
    };

    public static PlanRoot? At(
        ExpressionSyntax expression,
        ITypeSymbol? type,
        LinqCall? first,
        Compilation compilation)
    {
        if (Of(type, compilation) is { } plain)
        {
            return plain;
        }

        return type is not INamedTypeSymbol named ? null
            : ListOf(named, compilation) is { } list ? DerivedList.Of(list.TypeArguments[0], first)
            : CollectionRoots.Of(named, IsCreated(expression), compilation)?.Through(first);
    }

    private static INamedTypeSymbol? ListOf(INamedTypeSymbol type, Compilation compilation)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (IsList(current, compilation))
            {
                return current;
            }
        }

        return null;
    }

    private PlanRoot Through(LinqCall? first) =>
        Collection is { Walk: CollectionWalk.Immutable } && first is not null
        && LinqCall.IsImmutable(first.Method.ContainingType)
            ? this with { Kind = RootKind.Array }
            : this;

    public bool FitsGenericSites(IEnumerable<ITypeSymbol> types)
    {
        if (Collection is null || TypeParameterReader.Read([.. types, .. Written!]) is { IsEmpty: true })
        {
            return true;
        }

        return Collection.NamesElement && TypeParameterReader.Read(Others!) is { IsEmpty: true };
    }

    private static bool IsCreated(ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax inner => IsCreated(inner.Expression),
        _ => expression is ObjectCreationExpressionSyntax,
    };

    private static bool IsList(INamedTypeSymbol type, Compilation compilation) =>
        SymbolEqualityComparer.Default.Equals(type.OriginalDefinition,
            compilation.GetTypeByMetadataName(ListMetadataName));
}
