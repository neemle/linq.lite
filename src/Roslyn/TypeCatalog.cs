using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Neemle.LinqLite.Core.Plan;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// How the types of one helper are spelled (docs/design-stage-composition.md, 8.1), and which type parameters it repeats. A type is written fully qualified; a type parameter of the enclosing method or type is written by name and collected with its
/// constraints; an anonymous type is a synthetic class type parameter `__LinqLiteAnon&lt;n&gt;`, so the helper can take and return it (the call site passes no type arguments, they are inferred). Spelling a type registers what it names, so the
/// collected parameters are complete once the plan has been read.
/// </summary>
internal sealed class TypeCatalog
{
    private static readonly SymbolDisplayFormat Format = SymbolDisplayFormat.FullyQualifiedFormat;

    private readonly Dictionary<string, ITypeParameterSymbol> parameters = new(StringComparer.Ordinal);
    private readonly Dictionary<ITypeSymbol, string> anonymous = new(SymbolEqualityComparer.Default);

    /// <summary>Set when a type cannot be named in a helper: two type parameters of one name, a type parameter that is no identifier, a tuple of anonymous types.</summary>
    internal string? Refusal { get; private set; }

    internal ElementType Element(ITypeSymbol type) => new(Spell(type), type is ITypeParameterSymbol);

    internal string Spell(ITypeSymbol type)
    {
        Register(type);
        return Text(type);
    }

    private string Text(ITypeSymbol type)
    {
        if (type.IsAnonymousType) return anonymous[type];
        if (!ContainsAnonymous(type)) return type.ToDisplayString(Format);
        if (type is IArrayTypeSymbol array)
        {
            // The outermost array's rank specifier comes first: an array of int[,] is int[][,].
            var ranks = new StringBuilder();
            ITypeSymbol innermost = array;
            while (innermost is IArrayTypeSymbol level) { ranks.Append('[').Append(',', level.Rank - 1).Append(']'); innermost = level.ElementType; }
            return Text(innermost) + ranks;
        }
        var named = (INamedTypeSymbol)type;
        return named.ConstructedFrom.ToDisplayString(Format.WithGenericsOptions(SymbolDisplayGenericsOptions.None)) + "<" + string.Join(", ", named.TypeArguments.Select(Text)) + ">";
    }

    private static bool ContainsAnonymous(ITypeSymbol type) =>
        type.IsAnonymousType || type is IArrayTypeSymbol array && ContainsAnonymous(array.ElementType) || type is INamedTypeSymbol named && named.TypeArguments.Any(ContainsAnonymous);

    private void Register(ITypeSymbol type)
    {
        if (type.IsAnonymousType)
        {
            if (!anonymous.ContainsKey(type)) anonymous[type] = "__LinqLiteAnon" + anonymous.Count;
            return;
        }
        switch (type)
        {
            case ITypeParameterSymbol parameter:
                if (!SyntaxFacts.IsValidIdentifier(parameter.Name)) Refusal ??= $"the type parameter {parameter.Name} is not an identifier";
                else if (parameters.TryGetValue(parameter.Name, out var existing) && !SymbolEqualityComparer.Default.Equals(existing, parameter)) Refusal ??= $"two type parameters are named {parameter.Name}";
                else parameters[parameter.Name] = parameter;
                break;
            case IArrayTypeSymbol array:
                Register(array.ElementType);
                break;
            case INamedTypeSymbol named:
                if (named.IsTupleType && named.TypeArguments.Any(t => t.IsAnonymousType)) Refusal ??= "a tuple with an anonymous type";
                if (named.ContainingType != null) Register(named.ContainingType);
                foreach (var argument in named.TypeArguments) Register(argument);
                break;
        }
    }

    /// <summary>The type parameters of the helper: the synthetic ones for anonymous types (classes), then the ones of the enclosing method or type with their constraints repeated.</summary>
    internal ImmutableArray<PlanTypeParameter> TypeParameters()
    {
        if (anonymous.Values.Any(parameters.ContainsKey)) Refusal ??= "a type parameter is named like a synthetic anonymous type";
        // A constraint may name another type parameter, which the helper then repeats too.
        for (var known = -1; known != parameters.Count;)
        {
            known = parameters.Count;
            foreach (var parameter in parameters.Values.ToList())
                foreach (var constraint in parameter.ConstraintTypes) Register(constraint);
        }
        var result = ImmutableArray.CreateBuilder<PlanTypeParameter>();
        foreach (var name in anonymous.Values.ToList()) result.Add(new PlanTypeParameter(name, ["class"]));
        foreach (var parameter in parameters.Values)
        {
            var constraints = new List<string>();
            if (parameter.HasReferenceTypeConstraint) constraints.Add("class");
            // `unmanaged` implies `struct` and cannot be combined with it.
            if (parameter.HasValueTypeConstraint && !parameter.HasUnmanagedTypeConstraint) constraints.Add("struct");
            if (parameter.HasUnmanagedTypeConstraint) constraints.Add("unmanaged");
            if (parameter.HasNotNullConstraint) constraints.Add("notnull");
            constraints.AddRange(parameter.ConstraintTypes.Select(Spell));
            if (parameter.HasConstructorConstraint) constraints.Add("new()");
            result.Add(new PlanTypeParameter(parameter.Name, [.. constraints]));
        }
        return result.ToImmutable();
    }
}
