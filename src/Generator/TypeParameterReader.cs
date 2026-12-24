using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeParameterReader
{
    public static ImmutableArray<TypeParameter>? Read(IEnumerable<ITypeSymbol> types)
    {
        var found = new List<ITypeParameterSymbol>();
        foreach (var type in types)
        {
            Collect(type, found);
        }

        var result = ImmutableArray.CreateBuilder<TypeParameter>();
        foreach (var parameter in found)
        {
            if (parameter.AllowsRefLikeType)
            {
                return null;
            }

            result.Add(new TypeParameter(parameter.Name));
        }

        return result.ToImmutable();
    }

    private static void Collect(ITypeSymbol type, List<ITypeParameterSymbol> found)
    {
        switch (type)
        {
            case ITypeParameterSymbol parameter:
                if (found.Any(known => SymbolEqualityComparer.Default.Equals(known, parameter)))
                {
                    return;
                }

                found.Add(parameter);
                break;
            case IArrayTypeSymbol array:
                Collect(array.ElementType, found);
                break;
            default:
                foreach (var part in Parts(type))
                {
                    Collect(part, found);
                }

                break;
        }
    }

    private static IEnumerable<ITypeSymbol> Parts(ITypeSymbol type) => type switch
    {
        IPointerTypeSymbol pointer => [pointer.PointedAtType],
        IFunctionPointerTypeSymbol function => FunctionTypes.Of(function),
        INamedTypeSymbol { ContainingType: { } outer } nested => [outer, .. nested.TypeArguments],
        INamedTypeSymbol named => named.TypeArguments,
        _ => [],
    };
}
