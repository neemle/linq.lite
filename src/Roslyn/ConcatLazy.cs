using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

internal static class ConcatLazy
{
    private static readonly string[] Chain =
        ["Where", "Select", "Skip", "Take", "SkipWhile", "TakeWhile", "OfType", "Append", "Prepend"];

    private static readonly string[] Valued = ["Skip", "Take", "Append", "Prepend"];

    internal static bool Moves(ExpressionSyntax operand, ModelQueries queries)
    {
        var current = Unwrapped(operand);
        while (current is InvocationExpressionSyntax call && Method(call, queries) is { } method)
        {
            if (!ArgumentsMove(call, method, queries) || CallReceiver.Of(call, method) is not { } receiver)
                return false;
            current = Unwrapped(receiver);
        }
        return ConcatOperands.Moves(current, queries);
    }

    private static IMethodSymbol? Method(InvocationExpressionSyntax call, ModelQueries queries) =>
        queries.Symbol(call) is IMethodSymbol { ContainingType.Name: "Enumerable" } method
        && FrameworkLinqSymbols.IsFrameworkLinq(method) && Chain.Contains(method.Name)
        && method.ReturnType.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
            ? method
            : null;

    private static bool ArgumentsMove(InvocationExpressionSyntax call, IMethodSymbol method, ModelQueries queries) =>
        ConcatChain.Arguments(call, method).All(argument => argument.Expression is LambdaExpressionSyntax
            || Valued.Contains(method.Name) && ConcatOperands.Moves(argument.Expression, queries));

    private static ExpressionSyntax Unwrapped(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
        return expression;
    }
}
