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

    public static bool AreBound(IEnumerable<ITypeSymbol> types) => types.All(IsBound);

    public static bool IsCarried(ITypeSymbol type, Compilation compilation) =>
        IsLost(type, compilation) || IsDiagnosed(type, compilation);

    // A type no name of the generated file reaches; a diagnosed one is reached, but the compiler reports the name.
    public static bool IsLost(ITypeSymbol type, Compilation compilation) =>
        type is IDynamicTypeSymbol || (type is INamedTypeSymbol { TypeKind: not TypeKind.Error } named
            && (named.IsAnonymousType || !IsFound(named, compilation)));

    private static bool IsDiagnosed(ITypeSymbol type, Compilation compilation) =>
        type is INamedTypeSymbol { TypeKind: not TypeKind.Error } named
        && (named.GetAttributes().Any(IsDiagnosing)
            || FromExperimentalAssembly(named, compilation)
            || (named.ContainingType is not null && NamesDiagnosed(named.ContainingType, compilation)));

    private static bool NamesDiagnosed(ITypeSymbol type, Compilation compilation) =>
        IsDiagnosed(type, compilation) || type switch
        {
            IArrayTypeSymbol array => NamesDiagnosed(array.ElementType, compilation),
            INamedTypeSymbol named => named.TypeArguments.Any(argument => NamesDiagnosed(argument, compilation)),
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

    private static bool IsBound(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsBound(array.ElementType),
        ITypeParameterSymbol or IDynamicTypeSymbol => true,
        INamedTypeSymbol { IsAnonymousType: true } anonymous =>
            anonymous.GetMembers().OfType<IPropertySymbol>().All(property => IsBound(property.Type)),
        INamedTypeSymbol named => named.TypeKind != TypeKind.Error
            && named.TypeArguments.All(IsBound)
            && (named.ContainingType is null || IsBound(named.ContainingType)),
        _ => false,
    };

    private static bool IsFound(INamedTypeSymbol named, Compilation compilation) =>
        !named.IsFileLocal
        && compilation.IsSymbolAccessibleWithin(named.OriginalDefinition, compilation.Assembly)
        && (named.ContainingType is null
            ? IsFoundByFullName(named, compilation)
            : IsSpelled(named.ContainingType, compilation));

    private static bool IsSpelled(ITypeSymbol type, Compilation compilation) =>
        !IsLost(type, compilation) && type switch
        {
            IArrayTypeSymbol array => IsSpelled(array.ElementType, compilation),
            INamedTypeSymbol named => named.TypeArguments.All(argument => IsSpelled(argument, compilation)),
            _ => true,
        };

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
