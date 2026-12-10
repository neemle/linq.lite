using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ReportSyntax
{
    public const string QueryName = "query";

    public static bool IsEnumerableCall(SemanticModel model, InvocationExpressionSyntax call, CancellationToken cancellationToken) =>
        model.GetSymbolInfo(call, cancellationToken).Symbol is IMethodSymbol method && LinqCall.IsEnumerable(method.ContainingType);

    public static ExpressionSyntax Unparenthesized(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }

    public static bool IsReceiverOfEnumerableCall(SemanticModel model, ExpressionSyntax expression, CancellationToken cancellationToken) =>
        expression.Parent is MemberAccessExpressionSyntax member
        && member.Expression == expression
        && member.Parent is InvocationExpressionSyntax outer
        && outer.Expression == member
        && IsEnumerableCall(model, outer, cancellationToken);

    public static ExpressionSyntax Outermost(ExpressionSyntax expression)
    {
        while (expression.Parent is ParenthesizedExpressionSyntax parent)
        {
            expression = parent;
        }

        return expression;
    }
}
