using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

public static class ConcatOperands
{
    public static bool Admitted(
        InvocationExpressionSyntax call, IMethodSymbol method, ExpressionSyntax operand, SemanticModel model) =>
        ConcatChain.Later(call, model).All(later => MovesEarly(later.Expression, model)
            || later.IsOperand && DeferredRead(later.Expression, model) != null)
        && (ConcatChain.IsFirst(call, method, model) || MovesEarly(operand, model)
            || DeferredRead(operand, model) != null);

    public static ExpressionSyntax? Deferred(
        InvocationExpressionSyntax call, IMethodSymbol method, ExpressionSyntax operand, SemanticModel model) =>
        ConcatChain.IsFirst(call, method, model) || MovesEarly(operand, model) ? null : DeferredRead(operand, model);

    private static bool MovesEarly(ExpressionSyntax expression, SemanticModel model) =>
        Moves(expression, model) || IsReadWithAs(expression, model);

    private static ExpressionSyntax? DeferredRead(ExpressionSyntax operand, SemanticModel model)
    {
        if (Unwrapped(operand) is not CastExpressionSyntax cast) return null;
        var read = Unwrapped(cast.Expression);
        if (!IsLocalRead(read, model) || model.GetTypeInfo(cast).Type is not { } target) return null;
        var conversion = model.ClassifyConversion(cast.Expression, target);
        return conversion is { IsExplicit: true, IsReference: true, IsUserDefined: false } ? read : null;
    }

    private static bool IsReadWithAs(ExpressionSyntax expression, SemanticModel model)
    {
        if (Unwrapped(expression) is not BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AsExpression } cast)
            return false;
        if (!IsLocalRead(Unwrapped(cast.Left), model) || model.GetTypeInfo(cast).Type is not { } target) return false;
        var conversion = model.ClassifyConversion(cast.Left, target);
        return conversion is { IsUserDefined: false } && (conversion.IsReference || conversion.IsIdentity);
    }

    private static bool IsLocalRead(ExpressionSyntax expression, SemanticModel model) =>
        expression is IdentifierNameSyntax
        && model.GetSymbolInfo(expression).Symbol is ILocalSymbol or IParameterSymbol;

    private static ExpressionSyntax Unwrapped(ExpressionSyntax expression)
    {
        while (true)
        {
            ExpressionSyntax? inner = expression switch
            {
                ParenthesizedExpressionSyntax parenthesized => parenthesized.Expression,
                PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppress =>
                    suppress.Operand,
                _ => null,
            };
            if (inner == null) return expression;
            expression = inner;
        }
    }

    public static bool StepsMove(
        IReadOnlyList<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> steps, SemanticModel model)
    {
        var at = steps.ToList().FindIndex(step => step.Method == "Concat");
        return at < 0 || OperandMoves(steps[at].Arguments, at, model)
            && steps.Skip(at + 1).SelectMany(step => step.Arguments).All(a => Moves(a, model));
    }

    private static bool OperandMoves(IReadOnlyList<ExpressionSyntax> operand, int at, SemanticModel model) =>
        at == 0 || operand.All(a => Moves(a, model) || OperandPolicy.LazyOperand(a, model) && Harmless(a, model));

    public static bool Moves(ExpressionSyntax expression, SemanticModel model) =>
        expression is LambdaExpressionSyntax
        || (OperandPolicy.PureOperand(expression, model) || IsDefaultComparer(expression, model))
        && Harmless(expression, model);

    private static readonly string[] Comparers =
        ["System.Collections.Generic.EqualityComparer`1", "System.Collections.Generic.Comparer`1"];

    private static bool IsDefaultComparer(ExpressionSyntax expression, SemanticModel model) =>
        expression is MemberAccessExpressionSyntax
        && model.GetSymbolInfo(expression).Symbol is IPropertySymbol { IsStatic: true, Name: "Default" } property
        && Comparers.Any(name => IsFrameworkType(property.ContainingType.OriginalDefinition, name, model.Compilation));

    private static bool IsFrameworkType(INamedTypeSymbol type, string metadataName, Compilation compilation) =>
        compilation.GetTypesByMetadataName(metadataName)
            .Where(found => IsGlobalReference(found, compilation))
            .Distinct(SymbolEqualityComparer.Default)
            .ToList() is [var framework]
        && SymbolEqualityComparer.Default.Equals(framework, type);

    private static bool IsGlobalReference(INamedTypeSymbol type, Compilation compilation) =>
        type.ContainingAssembly is { } assembly
        && !SymbolEqualityComparer.Default.Equals(assembly, compilation.Assembly)
        && compilation.GetMetadataReference(assembly) is { Properties.Aliases: var aliases }
        && (aliases.IsEmpty || aliases.Contains("global"));

    private static bool Harmless(ExpressionSyntax expression, SemanticModel model) =>
        expression.DescendantNodesAndSelf().OfType<ExpressionSyntax>().All(node => Safe(node, model));

    private static bool Safe(ExpressionSyntax node, SemanticModel model)
    {
        if (model.GetConversion(node).IsUserDefined) return false;
        if (node is not CastExpressionSyntax cast) return true;
        if (model.GetTypeInfo(cast.Expression).Type is { TypeKind: TypeKind.Dynamic }) return false;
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
