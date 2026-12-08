using Microsoft.CodeAnalysis;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// The admission check of the front (docs/design-stage-composition.md, 8.1): a type the generated helper can name. A ref struct, `dynamic`, an error type and a private or protected type (or one nested in such a type) cannot be written in a helper of
/// another class, so a chain that uses one is out of scope for the front. Moved from the planner, which calls it.
/// </summary>
public static class TypeAdmission
{
    public static bool Usable(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol array) return Usable(array.ElementType);
        if (type is ITypeParameterSymbol) return true;
        if (type.IsAnonymousType) return true;
        if (type.IsRefLikeType || type.TypeKind is TypeKind.Dynamic or TypeKind.Error) return false;
        if (type is not INamedTypeSymbol named) return false;
        for (var parent = named; parent != null; parent = parent.ContainingType)
            if (parent.DeclaredAccessibility is Accessibility.Private or Accessibility.Protected or Accessibility.ProtectedAndInternal) return false;
        return (named.ContainingType == null || Usable(named.ContainingType)) && named.TypeArguments.All(Usable);
    }
}
