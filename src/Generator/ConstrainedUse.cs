using System.Linq;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

// A type parameter handed to a constrained one (T? of a struct is Nullable<T>): an interceptor writes no constraints.
internal static class ConstrainedUse
{
    public static bool In(ITypeSymbol type) => type switch
    {
        IArrayTypeSymbol array => In(array.ElementType),
        INamedTypeSymbol named => InArguments(named) || (named.ContainingType is { } outer && In(outer)),
        _ => false,
    };

    private static bool InArguments(INamedTypeSymbol named) => named.TypeArguments
        .Select((argument, index) => (argument, parameter: named.TypeParameters[index]))
        .Any(pair => In(pair.argument) || (pair.argument is ITypeParameterSymbol && IsConstrained(pair.parameter)));

    private static bool IsConstrained(ITypeParameterSymbol parameter) =>
        parameter.HasValueTypeConstraint
        || parameter.HasReferenceTypeConstraint
        || parameter.HasUnmanagedTypeConstraint
        || parameter.HasConstructorConstraint
        || parameter.ConstraintTypes.Length > 0;
}
