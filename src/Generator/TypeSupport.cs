using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeSupport
{
    private const string Obsolete = "System.ObsoleteAttribute";

    private const string Experimental = "System.Diagnostics.CodeAnalysis.ExperimentalAttribute";

    private const string PlatformExperimental = "Windows.Foundation.Metadata.ExperimentalAttribute";

    private const string PlatformDeprecated = "Windows.Foundation.Metadata.DeprecatedAttribute";

    public static bool CanBeWritten(IReadOnlyList<ITypeSymbol> types, bool generic, Compilation compilation) =>
        types.All(type => CanBeNamed(type, compilation))
        && (generic || !types.Any(type => NamesDiagnosed(type, compilation)));

    private static bool NamesDiagnosed(ITypeSymbol type, Compilation compilation) => type switch
    {
        IArrayTypeSymbol array => NamesDiagnosed(array.ElementType, compilation),
        INamedTypeSymbol named => named.GetAttributes().Any(IsDiagnosing)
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

    private static bool IsDiagnosing(AttributeData attribute) =>
        attribute.AttributeClass?.ToDisplayString()
            is Obsolete or Experimental or PlatformExperimental or PlatformDeprecated;

    private static bool Is(AttributeData attribute, string name) =>
        attribute.AttributeClass?.ToDisplayString() == name;

    private static bool CanBeNamed(ITypeSymbol type, Compilation compilation) => type switch
    {
        IArrayTypeSymbol array => CanBeNamed(array.ElementType, compilation),
        ITypeParameterSymbol => true,
        INamedTypeSymbol named => CanNamedBeNamed(named, compilation),
        _ => false,
    };

    private static bool CanNamedBeNamed(INamedTypeSymbol named, Compilation compilation) =>
        !named.IsAnonymousType
        && !named.IsFileLocal
        && named.TypeKind is not (TypeKind.Error or TypeKind.Dynamic)
        && compilation.IsSymbolAccessibleWithin(named.OriginalDefinition, compilation.Assembly)
        && named.TypeArguments.All(argument => CanBeNamed(argument, compilation))
        && (named.ContainingType is null
            ? IsFoundByFullName(named, compilation)
            : CanBeNamed(named.ContainingType, compilation));

    private static bool IsFoundByFullName(INamedTypeSymbol named, Compilation compilation) =>
        TypeFormat.IsKeyword(named)
        || (Reached(named.ContainingNamespace, compilation) is { } space
            && FrameworkNameGuard.Visible(compilation, space, named.Name, named.Arity)
                .SequenceEqual([named.OriginalDefinition], SymbolEqualityComparer.Default)
            && (named.Arity > 0 || Inner(space, named.Name) is null));

    private static INamespaceSymbol? Reached(INamespaceSymbol space, Compilation compilation)
    {
        if (space.IsGlobalNamespace)
        {
            return compilation.GlobalNamespace;
        }

        var outer = Reached(space.ContainingNamespace, compilation);
        return outer is null || FrameworkNameGuard.Visible(compilation, outer, space.Name, 0).Any()
            ? null
            : Inner(outer, space.Name);
    }

    private static INamespaceSymbol? Inner(INamespaceSymbol outer, string name) =>
        outer.GetMembers(name).OfType<INamespaceSymbol>().SingleOrDefault();
}
