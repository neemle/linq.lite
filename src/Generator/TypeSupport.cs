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

    // The SDK's analyzer reports CA2252, an error, in generated code too.
    private const string Preview = "System.Runtime.Versioning.RequiresPreviewFeaturesAttribute";

    public static bool AreBound(IEnumerable<ITypeSymbol> types, Compilation compilation)
    {
        var seen = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        return types.All(type => IsBound(type, compilation, seen));
    }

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
            IPointerTypeSymbol pointer => NamesDiagnosed(pointer.PointedAtType, compilation),
            IFunctionPointerTypeSymbol function =>
                FunctionTypes.Of(function).Any(part => NamesDiagnosed(part, compilation)),
            INamedTypeSymbol named => named.TypeArguments.Any(argument => NamesDiagnosed(argument, compilation)),
            _ => false,
        };

    private static bool FromExperimentalAssembly(INamedTypeSymbol type, Compilation compilation) =>
        !SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, compilation.Assembly)
        && type.ContainingAssembly.GetAttributes()
            .Concat(type.ContainingModule.GetAttributes())
            .Any(attribute => Is(attribute, Experimental) || Is(attribute, Preview));

    private static bool IsDiagnosing(AttributeData attribute) =>
        attribute.AttributeClass?.ToDisplayString()
            is Obsolete or Experimental or PlatformExperimental or PlatformDeprecated or Preview;

    private static bool Is(AttributeData attribute, string name) =>
        attribute.AttributeClass?.ToDisplayString() == name;

    private static bool IsBound(ITypeSymbol type, Compilation compilation, HashSet<ITypeSymbol> seen) => type switch
    {
        IArrayTypeSymbol array => IsBound(array.ElementType, compilation, seen),
        IPointerTypeSymbol or IFunctionPointerTypeSymbol => IsBoundPointer(type, compilation),
        ITypeParameterSymbol or IDynamicTypeSymbol => true,
        INamedTypeSymbol { IsAnonymousType: true } anonymous => !seen.Add(anonymous)
            || anonymous.GetMembers().OfType<IPropertySymbol>()
                .All(property => IsBound(property.Type, compilation, seen)),
        INamedTypeSymbol named => named.TypeKind != TypeKind.Error
            && Named(named).All(part => IsBound(part, compilation, seen)),
        _ => false,
    };

    private static IEnumerable<ITypeSymbol> Named(INamedTypeSymbol type) =>
        type.ContainingType is { } outer ? type.TypeArguments.Append(outer) : type.TypeArguments;

    private static bool IsBoundPointer(ITypeSymbol type, Compilation compilation) =>
        IsUnsafe(compilation) && type switch
        {
            IPointerTypeSymbol pointer => IsWritten(pointer.PointedAtType, compilation),
            IFunctionPointerTypeSymbol function =>
                ((CSharpCompilation)compilation).LanguageVersion >= LanguageVersion.CSharp9
                && FunctionTypes.Of(function).All(part => IsWritten(part, compilation)),
            _ => false,
        };

    private static bool IsUnsafe(Compilation compilation) =>
        compilation.Options is CSharpCompilationOptions { AllowUnsafe: true };

    public static bool IsWritten(ITypeSymbol type, Compilation compilation) =>
        AreBound([type], compilation) && IsSpelled(type, compilation) && !NamesDiagnosed(type, compilation);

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
            IPointerTypeSymbol or IFunctionPointerTypeSymbol => IsBoundPointer(type, compilation),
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
