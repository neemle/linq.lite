using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeSupport
{
    private const string Obsolete = "System.ObsoleteAttribute";

    private const string Experimental = "System.Diagnostics.CodeAnalysis.ExperimentalAttribute";

    public static bool CanBeWritten(IReadOnlyList<ITypeSymbol> types, bool generic, Compilation compilation) =>
        types.All(type => CanBeNamed(type, compilation))
        && (generic || !types.Any(type => NamesDiagnosed(type, compilation)));

    private static bool NamesDiagnosed(ITypeSymbol type, Compilation compilation) => type switch
    {
        IArrayTypeSymbol array => NamesDiagnosed(array.ElementType, compilation),
        INamedTypeSymbol named => named.GetAttributes().Any(a => Is(a, Obsolete) || Is(a, Experimental))
            || FromExperimentalAssembly(named, compilation)
            || named.TypeArguments.Any(argument => NamesDiagnosed(argument, compilation))
            || (named.ContainingType is not null && NamesDiagnosed(named.ContainingType, compilation)),
        _ => false,
    };

    private static bool FromExperimentalAssembly(INamedTypeSymbol type, Compilation compilation) =>
        !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly)
        && type.ContainingAssembly.GetAttributes()
            .Concat(type.ContainingModule.GetAttributes())
            .Any(attribute => Is(attribute, Experimental));

    private static bool Is(AttributeData attribute, string name) =>
        attribute.AttributeClass?.ToDisplayString() == name;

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
