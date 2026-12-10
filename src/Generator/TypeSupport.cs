using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeSupport
{
    public static bool CanBeNamed(ITypeSymbol type, Compilation compilation)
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
