using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static partial class QueryPlanner
{
    // An argument expression whose evaluation can neither fail nor have an effect, so evaluating it when the helper is called (before the calls of the stages in front of it, which the BCL makes first) cannot be seen:
    // a literal (null included), a local or a parameter, `!`, a cast of such an expression to a reference type, an array of such expressions, and the empty constructor or a collection initializer of a framework collection
    // (List<T>, HashSet<T>, ...) with such elements.
    private static bool PureOperand(ExpressionSyntax expression, SemanticModel model)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized: return PureOperand(parenthesized.Expression, model);
            case LiteralExpressionSyntax: return true;
            case IdentifierNameSyntax identifier: return model.GetSymbolInfo(identifier).Symbol is ILocalSymbol or IParameterSymbol;
            case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppress: return PureOperand(suppress.Operand, model);
            case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression, Operand: LiteralExpressionSyntax }: return true;
            case CastExpressionSyntax cast: return model.GetTypeInfo(cast).Type is { IsReferenceType: true } && model.GetTypeInfo(cast.Expression).Type is null or { IsReferenceType: true } && PureOperand(cast.Expression, model);
            case ImplicitArrayCreationExpressionSyntax implicitArray: return implicitArray.Initializer.Expressions.All(e => PureOperand(e, model));
            case ArrayCreationExpressionSyntax { Initializer: { } initializer } array: return array.Type.RankSpecifiers.All(r => r.Sizes.All(sz => sz is OmittedArraySizeExpressionSyntax)) && initializer.Expressions.All(e => PureOperand(e, model));
            case ObjectCreationExpressionSyntax creation:
                if (creation.ArgumentList is { Arguments.Count: > 0 } || model.GetTypeInfo(creation).Type is not INamedTypeSymbol { IsReferenceType: true } type || type.ContainingNamespace.ToDisplayString() != "System.Collections.Generic" || !type.Locations.All(l => !l.IsInSource)) return false;
                return creation.Initializer == null || creation.Initializer.Expressions.All(e => e is not AssignmentExpressionSyntax && PureOperand(e, model));
            default: return false;
        }
    }
}
