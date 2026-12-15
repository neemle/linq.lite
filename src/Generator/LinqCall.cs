using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal sealed record LinqCall(IMethodSymbol Method, OperatorKind? Operator, TerminalKind? Terminal)
{
    public static LinqCall? Bind(IMethodSymbol? method)
    {
        if (method is null || method.ReducedFrom is null || !IsEnumerable(method.ContainingType))
        {
            return null;
        }

        var op = AsOperator(method);
        var terminal = AsTerminal(method);
        return op is null && terminal is null ? null : new LinqCall(method, op, terminal);
    }

    internal static bool IsEnumerable(INamedTypeSymbol type) =>
        type is { Name: "Enumerable", ContainingNamespace: { Name: "Linq", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } }
        && type.ContainingAssembly.Name == "System.Linq";

    private static OperatorKind? AsOperator(IMethodSymbol method)
    {
        if (method.Parameters.Length != 1 || !IsFunction(method.Parameters[0].Type))
        {
            return null;
        }

        var function = (INamedTypeSymbol)method.Parameters[0].Type;
        return (method.Name, method.TypeArguments.Length) switch
        {
            ("Where", 1) when function.TypeArguments[1].SpecialType == SpecialType.System_Boolean => OperatorKind.Where,
            ("Select", 2) => OperatorKind.Select,
            _ => null,
        };
    }

    private static TerminalKind? AsTerminal(IMethodSymbol method) => method.Parameters.Length switch
    {
        0 => AsPlainTerminal(method),
        1 => AsPredicateTerminal(method),
        _ => null,
    };

    private static TerminalKind? AsPlainTerminal(IMethodSymbol method)
    {
        if (!TerminalForms.TryPlain(method.Name, out var kind))
        {
            return null;
        }

        return kind switch
        {
            TerminalKind.Sum => method.TypeArguments.Length == 0 && method.ReturnType.SpecialType == SpecialType.System_Int32 ? kind : null,
            _ => method.TypeArguments.Length == 1 ? kind : null,
        };
    }

    private static TerminalKind? AsPredicateTerminal(IMethodSymbol method)
    {
        var declared = method.OriginalDefinition.Parameters[0].Type;
        var known = TerminalForms.TryPredicate(method.Name, out var kind);
        if (!known || method.TypeArguments.Length != 1 || !IsFunction(declared))
        {
            return null;
        }

        return ((INamedTypeSymbol)declared).TypeArguments[1].SpecialType == SpecialType.System_Boolean ? kind : null;
    }

    private static bool IsFunction(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "Func", TypeArguments.Length: 2 } function && IsSystem(function);

    private static bool IsSystem(INamedTypeSymbol type) =>
        type.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true };
}
