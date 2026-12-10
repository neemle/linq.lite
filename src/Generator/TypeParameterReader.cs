using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class TypeParameterReader
{
    public static ImmutableArray<TypeParameter>? Read(IEnumerable<ITypeSymbol> types)
    {
        var found = new List<ITypeParameterSymbol>();
        foreach (var type in types)
        {
            Collect(type, found);
        }

        var result = ImmutableArray.CreateBuilder<TypeParameter>();
        foreach (var parameter in found)
        {
            if (parameter.AllowsRefLikeType)
            {
                return null;
            }

            result.Add(new TypeParameter(parameter.Name, [.. Constraints(parameter)]));
        }

        return result.ToImmutable();
    }

    private static void Collect(ITypeSymbol type, List<ITypeParameterSymbol> found)
    {
        switch (type)
        {
            case ITypeParameterSymbol parameter:
                if (found.Any(known => SymbolEqualityComparer.Default.Equals(known, parameter)))
                {
                    return;
                }

                found.Add(parameter);
                foreach (var constraint in parameter.ConstraintTypes)
                {
                    Collect(constraint, found);
                }

                break;
            case IArrayTypeSymbol array:
                Collect(array.ElementType, found);
                break;
            case INamedTypeSymbol named:
                foreach (var argument in named.TypeArguments)
                {
                    Collect(argument, found);
                }

                break;
        }
    }

    private static IEnumerable<string> Constraints(ITypeParameterSymbol parameter)
    {
        if (parameter.HasReferenceTypeConstraint)
        {
            yield return parameter.ReferenceTypeConstraintNullableAnnotation == NullableAnnotation.Annotated ? "class?" : "class";
        }

        if (parameter.HasUnmanagedTypeConstraint)
        {
            yield return "unmanaged";
        }
        else if (parameter.HasValueTypeConstraint)
        {
            yield return "struct";
        }

        if (parameter.HasNotNullConstraint)
        {
            yield return "notnull";
        }

        foreach (var constraint in parameter.ConstraintTypes)
        {
            yield return TypeFormat.Text(constraint);
        }

        if (parameter.HasConstructorConstraint && !parameter.HasValueTypeConstraint && !parameter.HasUnmanagedTypeConstraint)
        {
            yield return "new()";
        }
    }
}
