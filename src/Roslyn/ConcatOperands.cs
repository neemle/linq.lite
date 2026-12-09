using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

public static class ConcatOperands
{
    public static bool Admitted(
        InvocationExpressionSyntax call, IMethodSymbol method, ExpressionSyntax operand, SemanticModel model)
    {
        var queries = new ModelQueries(model);
        return ConcatChain.Later(call, model).All(later => MovesEarly(later.Expression, queries)
                || later.IsOperand && DeferredRead(later.Expression, queries) != null)
            && (ConcatChain.IsFirst(call, method, model) || MovesEarly(operand, queries)
                || DeferredRead(operand, queries) != null);
    }

    public static ExpressionSyntax? Deferred(
        InvocationExpressionSyntax call, IMethodSymbol method, ExpressionSyntax operand, SemanticModel model)
    {
        var queries = new ModelQueries(model);
        return ConcatChain.IsFirst(call, method, model) || MovesEarly(operand, queries)
            ? null
            : DeferredRead(operand, queries);
    }

    private static bool MovesEarly(ExpressionSyntax expression, ModelQueries model) =>
        Moves(expression, model) || IsReadWithAs(expression, model);

    private static ExpressionSyntax? DeferredRead(ExpressionSyntax operand, ModelQueries model)
    {
        if (Unwrapped(operand) is not CastExpressionSyntax cast) return null;
        var read = Unwrapped(cast.Expression);
        if (!IsLocalRead(read, model) || model.Type(cast) is not { } target) return null;
        var conversion = model.Classify(cast.Expression, target);
        return conversion is { IsExplicit: true, IsReference: true, IsUserDefined: false } ? read : null;
    }

    private static bool IsReadWithAs(ExpressionSyntax expression, ModelQueries model)
    {
        if (Unwrapped(expression) is not BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AsExpression } cast)
            return false;
        if (!IsLocalRead(Unwrapped(cast.Left), model) || model.Type(cast) is not { } target) return false;
        var conversion = model.Classify(cast.Left, target);
        return conversion is { IsUserDefined: false } && (conversion.IsReference || conversion.IsIdentity);
    }

    private static bool IsLocalRead(ExpressionSyntax expression, ModelQueries model) =>
        expression is IdentifierNameSyntax
        && model.Symbol(expression) is ILocalSymbol or IParameterSymbol;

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
        IReadOnlyList<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> steps, SemanticModel model) =>
        StepsMove(steps, new ModelQueries(model));

    internal static bool StepsMove(
        IReadOnlyList<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> steps, ModelQueries model)
    {
        var at = steps.ToList().FindIndex(step => step.Method == "Concat");
        return at < 0 || OperandMoves(steps, at, model)
            && steps.Skip(at + 1).SelectMany(step => step.Arguments).All(a => Moves(a, model));
    }

    private static bool OperandMoves(
        IReadOnlyList<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> steps, int at, ModelQueries model) =>
        at == 0 || steps[at].Arguments.All(
            a => Moves(a, model) || LeadsTakeLambdas(steps, at) && ConcatLazy.Moves(a, model));

    private static bool LeadsTakeLambdas(
        IReadOnlyList<(string Method, IReadOnlyList<ExpressionSyntax> Arguments)> steps, int at) =>
        steps.Take(at).All(step => step.Arguments.All(argument => argument is LambdaExpressionSyntax));

    public static bool Moves(ExpressionSyntax expression, SemanticModel model) =>
        Moves(expression, new ModelQueries(model));

    internal static bool Moves(ExpressionSyntax expression, ModelQueries model) =>
        expression is LambdaExpressionSyntax
        || (OperandPolicy.PureOperand(expression, model) || IsDefaultComparer(expression, model))
        && Harmless(expression, model);

    private static readonly string[] Comparers =
        ["System.Collections.Generic.EqualityComparer`1", "System.Collections.Generic.Comparer`1"];

    private static bool IsDefaultComparer(ExpressionSyntax expression, ModelQueries model) =>
        expression is MemberAccessExpressionSyntax
        && model.Symbol(expression) is IPropertySymbol { IsStatic: true, Name: "Default" } property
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

    private static bool Harmless(ExpressionSyntax expression, ModelQueries model) =>
        expression.DescendantNodesAndSelf().OfType<ExpressionSyntax>().All(node => Safe(node, model));

    private static bool Safe(ExpressionSyntax node, ModelQueries model)
    {
        if (model.Conversion(node).IsUserDefined) return false;
        if (node is not CastExpressionSyntax cast) return true;
        if (model.Type(cast.Expression) is { TypeKind: TypeKind.Dynamic }) return false;
        var target = model.Type(cast);
        return IsNull(cast.Expression) || target != null && Cannot(model.Classify(cast.Expression, target));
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
