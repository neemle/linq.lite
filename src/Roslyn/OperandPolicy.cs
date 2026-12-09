using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

/// <summary>
/// Which operands of a query may be evaluated when the helper is called instead of where the BCL evaluates them (docs/design-stage-composition.md, 6.3, rule 3): an operand is pure when evaluating it early can neither fail nor have an effect that a caller
/// can tell. An operand that is not makes the plan declined, never guessed. Moved from the planner's PureOperands file.
/// </summary>
public static class OperandPolicy
{
    // An argument expression whose evaluation can neither fail nor have an effect, so evaluating it when the helper is called (before the calls of the stages in front of it, which the BCL makes first) cannot be seen:
    // a literal (null included), a local or a parameter, `!`, a cast of such an expression to a reference type, an array of such expressions, and the empty constructor or a collection initializer of a framework collection
    // (List<T>, HashSet<T>, ...) with such elements.
    public static bool PureOperand(ExpressionSyntax expression, SemanticModel model) =>
        PureOperand(expression, new ModelQueries(model));

    internal static bool PureOperand(ExpressionSyntax expression, ModelQueries model)
    {
        switch (expression)
        {
            case ParenthesizedExpressionSyntax parenthesized: return PureOperand(parenthesized.Expression, model);
            case LiteralExpressionSyntax: return true;
            case IdentifierNameSyntax identifier: return model.Symbol(identifier) is ILocalSymbol or IParameterSymbol;
            case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppress: return PureOperand(suppress.Operand, model);
            case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.UnaryMinusExpression, Operand: LiteralExpressionSyntax }: return true;
            case CastExpressionSyntax cast: return model.Type(cast) is { IsReferenceType: true } && model.Type(cast.Expression) is null or { IsReferenceType: true } && PureOperand(cast.Expression, model);
            case ImplicitArrayCreationExpressionSyntax implicitArray: return implicitArray.Initializer.Expressions.All(e => PureOperand(e, model));
            case ArrayCreationExpressionSyntax { Initializer: { } initializer } array: return array.Type.RankSpecifiers.All(r => r.Sizes.All(sz => sz is OmittedArraySizeExpressionSyntax)) && initializer.Expressions.All(e => PureOperand(e, model));
            case ObjectCreationExpressionSyntax creation:
                if (creation.ArgumentList is { Arguments.Count: > 0 } || model.Type(creation) is not INamedTypeSymbol { IsReferenceType: true } type || type.ContainingNamespace.ToDisplayString() != "System.Collections.Generic" || !type.Locations.All(l => !l.IsInSource)) return false;
                return PureInitializer(creation, type, model);
            default: return false;
        }
    }

    private static bool PureInitializer(
        ObjectCreationExpressionSyntax creation, INamedTypeSymbol type, ModelQueries model) =>
        creation.Initializer is not { Expressions: { Count: > 0 } expressions }
        || IsFrameworkList(type, model)
        && expressions.All(e => e is not AssignmentExpressionSyntax && PureOperand(e, model));

    private static bool IsFrameworkList(INamedTypeSymbol type, ModelQueries model) =>
        SymbolEqualityComparer.Default.Equals(
            model.Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1"), type.OriginalDefinition);

    // A deferred LINQ chain over a pure operand (b.Where(...), b.Select(...).Skip(1)): building it has no effect and can fail only with an ArgumentNullException for a null root, the same exception the stages in front of it raise for a
    // null source, so evaluating it when the helper is called (the BCL calls it as the argument of its stage, after the stages in front were built) changes nothing a caller can tell. Its lambdas run only when the sequence is enumerated.
    public static bool LazyOperand(ExpressionSyntax expression, SemanticModel model)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized) expression = parenthesized.Expression;
        if (PureOperand(expression, model)) return true;
        return expression is InvocationExpressionSyntax call && model.GetSymbolInfo(call).Symbol is IMethodSymbol { ContainingType: { } type } method && FrameworkLinqSymbols.IsFrameworkLinq(method) && type.ToDisplayString() == "System.Linq.Enumerable"
            && method.Name is "Where" or "Select" or "Skip" or "Take" or "SkipWhile" or "TakeWhile" or "Distinct" or "OfType" or "Append" or "Prepend" or "Concat" && method.ReturnType.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_IEnumerable_T
            && CallReceiver.Of(call, method) is { } receiver && LazyOperand(receiver, model)
            && call.ArgumentList.Arguments.All(a => a.NameColon == null && a.RefKindKeyword.RawKind == 0 && (a.Expression is LambdaExpressionSyntax || LazyOperand(a.Expression, model)));
    }
}
