using LinqLite.Emit;
using Microsoft.CodeAnalysis;

namespace LinqLite.Generator;

internal sealed record LinqCall(IMethodSymbol Method, OperatorKind? Operator, TerminalKind? Terminal)
{
    public ArgumentKind Argument => TakesCount(Method) ? ArgumentKind.Count : ArgumentKind.Delegate;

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
        type is
        {
            Name: "Enumerable",
            ContainingNamespace:
            {
                Name: "Linq",
                ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
            }
        }
        && type.ContainingAssembly.Name == "System.Linq";

    private static OperatorKind? AsOperator(IMethodSymbol method)
    {
        if (method.Parameters.Length != 1)
        {
            return null;
        }

        return TakesCount(method) ? AsCountOperator(method) : AsDelegateOperator(method);
    }

    private static bool TakesCount(IMethodSymbol method) =>
        method.Parameters.Length == 1
        && method.OriginalDefinition.Parameters[0].Type.SpecialType == SpecialType.System_Int32;

    private static OperatorKind? AsCountOperator(IMethodSymbol method) =>
        (method.Name, method.TypeArguments.Length) switch
        {
            ("Skip", 1) => OperatorKind.Skip,
            ("Take", 1) => OperatorKind.Take,
            _ => null,
        };

    private static OperatorKind? AsDelegateOperator(IMethodSymbol method)
    {
        if (!IsFunction(method.Parameters[0].Type))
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
        1 => AsArgumentTerminal(method) ?? AsFoldTerminal(method),
        _ => AsFoldTerminal(method),
    };

    private static TerminalKind? AsFoldTerminal(IMethodSymbol method) =>
        FoldForms.Of(method.ReducedFrom!.OriginalDefinition) is { } form
        && TerminalForms.TryForm(form, method.Name, out var kind)
            ? kind
            : null;

    private static TerminalKind? AsPlainTerminal(IMethodSymbol method)
    {
        if (!TerminalForms.TryForm(TerminalArgumentForm.None, method.Name, out var kind))
        {
            return null;
        }

        if (TerminalForms.OverInt(kind))
        {
            return AsIntTerminal(method, kind);
        }

        return method.TypeArguments.Length == 1 ? kind : null;
    }

    private static TerminalKind? AsIntTerminal(IMethodSymbol method, TerminalKind kind) =>
        method.TypeArguments.Length == 0 && method.ReturnType.SpecialType == SpecialType.System_Int32 ? kind : null;

    private static TerminalKind? AsArgumentTerminal(IMethodSymbol method)
    {
        var declared = method.OriginalDefinition.Parameters[0].Type;
        if (method.TypeArguments.Length != 1 || ArgumentForm(declared) is not { } form)
        {
            return null;
        }

        return TerminalForms.TryForm(form, method.Name, out var kind) ? kind : null;
    }

    private static TerminalArgumentForm? ArgumentForm(ITypeSymbol declared) => declared switch
    {
        ITypeParameterSymbol => TerminalArgumentForm.Value,
        { SpecialType: SpecialType.System_Int32 } => TerminalArgumentForm.Index,
        _ when IsPredicate(declared) => TerminalArgumentForm.Predicate,
        _ => null,
    };

    private static bool IsPredicate(ITypeSymbol declared) =>
        IsFunction(declared)
        && ((INamedTypeSymbol)declared).TypeArguments[1].SpecialType == SpecialType.System_Boolean;

    private static bool IsFunction(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "Func", TypeArguments.Length: 2 } function && IsSystem(function);

    private static bool IsSystem(INamedTypeSymbol type) =>
        type.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true };
}
