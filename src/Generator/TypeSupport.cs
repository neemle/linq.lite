using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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
        IPointerTypeSymbol pointer => NamesDiagnosed(pointer.PointedAtType, compilation),
        IFunctionPointerTypeSymbol function =>
            FunctionTypes.Of(function).Any(part => NamesDiagnosed(part, compilation)),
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
        IPointerTypeSymbol pointer => IsUnsafe(compilation) && CanBeNamed(pointer.PointedAtType, compilation),
        IFunctionPointerTypeSymbol function =>
            IsUnsafe(compilation)
            && ((CSharpCompilation)compilation).LanguageVersion >= LanguageVersion.CSharp9
            && FunctionTypes.Of(function).All(part => CanBeNamed(part, compilation)),
        ITypeParameterSymbol => true,
        INamedTypeSymbol named => CanNamedBeNamed(named, compilation),
        _ => false,
    };

    private static bool IsUnsafe(Compilation compilation) =>
        compilation.Options is CSharpCompilationOptions { AllowUnsafe: true };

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
        named.SpecialType != SpecialType.None
        || Merged(compilation.GlobalNamespace, named.ContainingNamespace)?
            .GetTypeMembers(named.Name, named.Arity)
            .Where(type => compilation.IsSymbolAccessibleWithin(type, compilation.Assembly))
            .SequenceEqual([named.OriginalDefinition], SymbolEqualityComparer.Default) == true;

    private static INamespaceSymbol? Merged(INamespaceSymbol root, INamespaceSymbol space) => space.IsGlobalNamespace
        ? root
        : Merged(root, space.ContainingNamespace)?.GetMembers(space.Name).OfType<INamespaceSymbol>().SingleOrDefault();
}
