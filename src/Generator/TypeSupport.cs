using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeSupport
{
    public static bool CanBeWritten(IReadOnlyList<ITypeSymbol> types, bool generic, Compilation compilation) =>
        types.All(type => CanBeNamed(type, compilation)) && (generic || !types.Any(NamesObsolete));

    private static bool NamesObsolete(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => NamesObsolete(array.ElementType),
        INamedTypeSymbol named => named.GetAttributes().Any(IsObsolete)
            || named.TypeArguments.Any(NamesObsolete)
            || (named.ContainingType is not null && NamesObsolete(named.ContainingType)),
        _ => false,
    };

    private static bool IsObsolete(AttributeData attribute) =>
        attribute.AttributeClass?.ToDisplayString() == "System.ObsoleteAttribute";

    private static bool CanBeNamed(ITypeSymbol type, Compilation compilation)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                return CanBeNamed(array.ElementType, compilation);
            case ITypeParameterSymbol:
                return true;
            case INamedTypeSymbol named:
                return !named.IsAnonymousType
                    && !named.IsFileLocal
                    && named.TypeKind is not (TypeKind.Error or TypeKind.Dynamic)
                    && compilation.IsSymbolAccessibleWithin(named.OriginalDefinition, compilation.Assembly)
                    && named.TypeArguments.All(argument => CanBeNamed(argument, compilation))
                    && (named.ContainingType is null || CanBeNamed(named.ContainingType, compilation));
            default:
                return false;
        }
    }
}
