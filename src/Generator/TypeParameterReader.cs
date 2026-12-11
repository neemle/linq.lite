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
            case INamedTypeSymbol named:
                foreach (var argument in named.TypeArguments)
                {
                    Collect(argument, found);
                }

                break;
        }
    }
}
