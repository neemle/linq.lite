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

    public static bool IsCarried(ITypeSymbol type) => type is INamedTypeSymbol { IsAnonymousType: true };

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
        _ when IsCarried(type) => IsBound(type),
        INamedTypeSymbol named => CanNamedBeNamed(named, compilation),
        _ => false,
    };

    private static bool CanNamedBeNamed(INamedTypeSymbol named, Compilation compilation) =>
        !named.IsFileLocal
        && named.TypeKind is not (TypeKind.Error or TypeKind.Dynamic)
        && compilation.IsSymbolAccessibleWithin(named.OriginalDefinition, compilation.Assembly)
        && named.TypeArguments.All(argument => CanBeNamed(argument, compilation))
        && (named.ContainingType is null
            ? IsFoundByFullName(named, compilation)
            : CanBeNamed(named.ContainingType, compilation));

    private static bool IsBound(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => IsBound(array.ElementType),
        INamedTypeSymbol { IsAnonymousType: true } anonymous =>
            anonymous.GetMembers().OfType<IPropertySymbol>().All(property => IsBound(property.Type)),
        INamedTypeSymbol named => named.TypeKind != TypeKind.Error
            && named.TypeArguments.All(IsBound)
            && (named.ContainingType is null || IsBound(named.ContainingType)),
        _ => true,
    };

    private static bool IsFoundByFullName(INamedTypeSymbol named, Compilation compilation) =>
        named.SpecialType != SpecialType.None
        || Merged(compilation.GlobalNamespace, named.ContainingNamespace)?
            .GetTypeMembers(named.Name, named.Arity)
            .Where(type => compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
            .SequenceEqual([named.OriginalDefinition], SymbolEqualityComparer.Default) == true;

    private static INamespaceSymbol? Merged(INamespaceSymbol root, INamespaceSymbol space) => space.IsGlobalNamespace
        ? root
        : Merged(root, space.ContainingNamespace)?.GetMembers(space.Name).OfType<INamespaceSymbol>().SingleOrDefault();
}
