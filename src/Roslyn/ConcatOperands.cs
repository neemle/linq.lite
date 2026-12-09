using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

public static class ConcatOperands
{
    public static bool Admitted(
        InvocationExpressionSyntax call, IMethodSymbol method, ExpressionSyntax operand, SemanticModel model) =>
        ConcatChain.Later(call, model).All(e => Moves(e, model))
        && (ConcatChain.IsFirst(call, method, model) || Moves(operand, model));

    public static bool StepsMove(
        IReadOnlyList<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> steps, SemanticModel model)
    {
        var at = steps.ToList().FindIndex(step => step.Method == "Concat");
        return at < 0 || OperandMoves(steps[at].Arguments, at, model)
            && steps.Skip(at + 1).SelectMany(step => step.Arguments).All(a => Moves(a, model));
    }

    private static bool OperandMoves(IReadOnlyList<ExpressionSyntax> operand, int at, SemanticModel model) =>
        at == 0 || operand.All(a => Moves(a, model) || OperandPolicy.LazyOperand(a, model));

    public static bool Moves(ExpressionSyntax expression, SemanticModel model) =>
        expression is LambdaExpressionSyntax
        || (OperandPolicy.PureOperand(expression, model) || IsDefaultComparer(expression, model))
        && Harmless(expression, model);

    private static bool IsDefaultComparer(ExpressionSyntax expression, SemanticModel model) =>
        expression is MemberAccessExpressionSyntax
        && model.GetSymbolInfo(expression).Symbol is IPropertySymbol { IsStatic: true, Name: "Default" } property
        && property.ContainingType.ContainingAssembly?.Identity is { } identity
        && FrameworkLinq.IsFrameworkAssembly(identity.PublicKeyToken.AsSpan())
        && property.ContainingType.OriginalDefinition.ToDisplayString()
            is "System.Collections.Generic.EqualityComparer<T>" or "System.Collections.Generic.Comparer<T>";

    private static bool Harmless(ExpressionSyntax expression, SemanticModel model) =>
        expression.DescendantNodesAndSelf().OfType<ExpressionSyntax>().All(node => Safe(node, model));

    private static bool Safe(ExpressionSyntax node, SemanticModel model)
    {
        if (model.GetConversion(node).IsUserDefined) return false;
        if (node is not CastExpressionSyntax cast) return true;
        var target = model.GetTypeInfo(cast).Type;
        return IsNull(cast.Expression) || target != null && Cannot(model.ClassifyConversion(cast.Expression, target));
    }

    private static bool Cannot(Conversion conversion) => conversion.IsImplicit && !conversion.IsUserDefined;

    private static bool IsNull(ExpressionSyntax expression) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => IsNull(parenthesized.Expression),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppress =>
            IsNull(suppress.Operand),
        _ => expression.IsKind(SyntaxKind.NullLiteralExpression),
    };
}
