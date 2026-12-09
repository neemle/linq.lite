using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

internal static class ConcatChain
{
    public static bool IsFirst(InvocationExpressionSyntax call, IMethodSymbol method, SemanticModel model)
    {
        var receiver = CallReceiver.Of(call, method);
        while (receiver is ParenthesizedExpressionSyntax parenthesized) receiver = parenthesized.Expression;
        return receiver == null || !PlanReader.IsChainCall(model, receiver, out _, out var before)
            || PlanReader.Terminals.Contains(before.Name);
    }

    public static IEnumerable<(ExpressionSyntax Expression, bool IsOperand)> Later(
        InvocationExpressionSyntax call, SemanticModel model)
    {
        var current = call;
        while (Next(current, model) is var (next, method))
        {
            foreach (var argument in Arguments(next, method)) yield return (argument, method.Name == "Concat");
            if (PlanReader.Terminals.Contains(method.Name)) yield break;
            current = next;
        }
    }

    private static IEnumerable<ExpressionSyntax> Arguments(InvocationExpressionSyntax call, IMethodSymbol method) =>
        (method.ReducedFrom != null ? call.ArgumentList.Arguments : call.ArgumentList.Arguments.Skip(1))
        .Select(argument => argument.Expression);

    private static (InvocationExpressionSyntax Call, IMethodSymbol Method)? Next(
        InvocationExpressionSyntax current, SemanticModel model)
    {
        SyntaxNode child = current;
        var parent = current.Parent;
        while (parent is ParenthesizedExpressionSyntax) (child, parent) = (parent, parent.Parent);
        InvocationExpressionSyntax? next = parent switch
        {
            MemberAccessExpressionSyntax { Parent: InvocationExpressionSyntax call } access
                when access.Expression == child && call.Expression == access => call,
            ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax call } argument
                when call.ArgumentList.Arguments[0] == argument => call,
            _ => null,
        };
        return next != null && PlanReader.IsChainCall(model, next, out var chain, out var method)
            ? (chain, method)
            : null;
    }
}
