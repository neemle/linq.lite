using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

internal static class ConcatOperands
{
    public static bool Admitted(
        ExpressionSyntax operand, bool first, IEnumerable<ExpressionSyntax> later, SemanticModel model) =>
        later.All(e => e is LambdaExpressionSyntax || OperandPolicy.PureOperand(e, model))
        && (first || OperandPolicy.PureOperand(operand, model) && CastsCannotThrow(operand));

    private static bool CastsCannotThrow(ExpressionSyntax expression) =>
        expression.DescendantNodesAndSelf().OfType<CastExpressionSyntax>().All(cast => IsNull(cast.Expression));

    private static bool IsNull(ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => IsNull(parenthesized.Expression),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppress =>
            IsNull(suppress.Operand),
        _ => expression.IsKind(SyntaxKind.NullLiteralExpression),
    };
}
