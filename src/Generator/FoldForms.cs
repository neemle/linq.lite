using System.Collections.Immutable;
using System.Linq;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal static class FoldForms
{
    public static TerminalArgumentForm? Of(IMethodSymbol definition)
    {
        var types = definition.TypeParameters;
        var arguments = definition.Parameters.Skip(1).Select(parameter => parameter.Type).ToArray();
        if (types.Length != arguments.Length || arguments.Length == 0)
        {
            return null;
        }

        return arguments.Length == 1 ? Unseeded(types, arguments[0]) : Seeded(types, arguments);
    }

    private static TerminalArgumentForm? Unseeded(ImmutableArray<ITypeParameterSymbol> types, ITypeSymbol func) =>
        IsFunction(func, types[0], types[0], types[0]) ? TerminalArgumentForm.Fold : null;

    private static TerminalArgumentForm? Seeded(ImmutableArray<ITypeParameterSymbol> types, ITypeSymbol[] arguments)
    {
        if (!Is(arguments[0], types[1]) || !IsFunction(arguments[1], types[1], types[0], types[1]))
        {
            return null;
        }

        return arguments.Length switch
        {
            2 => TerminalArgumentForm.SeededFold,
            3 when IsFunction(arguments[2], types[1], types[2]) => TerminalArgumentForm.SelectedFold,
            _ => null,
        };
    }

    private static bool IsFunction(ITypeSymbol type, params ITypeParameterSymbol[] expected) =>
        type is INamedTypeSymbol { Name: "Func", ContainingNamespace: { Name: "System" } space } function
        && space.ContainingNamespace.IsGlobalNamespace
        && function.TypeArguments.Length == expected.Length
        && function.TypeArguments.Zip(expected, Is).All(same => same);

    private static bool Is(ITypeSymbol type, ITypeParameterSymbol parameter) =>
        SymbolEqualityComparer.Default.Equals(type, parameter);
}
