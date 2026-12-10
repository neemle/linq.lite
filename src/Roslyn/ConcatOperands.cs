using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

public static class ConcatOperands
{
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
        || (Purity.Pure(expression, model) || IsDefaultComparer(expression, model))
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
        if (model.Type(node) is { TypeKind: TypeKind.Dynamic } || model.Conversion(node).IsUserDefined) return false;
        if (node is not CastExpressionSyntax cast) return true;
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
