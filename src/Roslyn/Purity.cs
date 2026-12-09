using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Neemle.LinqLite.Roslyn;

internal static class Purity
{
    internal static bool Pure(ExpressionSyntax expression, ModelQueries model) => expression switch
    {
        ParenthesizedExpressionSyntax parenthesized => Pure(parenthesized.Expression, model),
        LiteralExpressionSyntax => true,
        IdentifierNameSyntax identifier => model.Symbol(identifier) is ILocalSymbol or IParameterSymbol,
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppress =>
            Pure(suppress.Operand, model),
        PrefixUnaryExpressionSyntax
        {
            RawKind: (int)SyntaxKind.UnaryMinusExpression, Operand: LiteralExpressionSyntax,
        } => true,
        CastExpressionSyntax cast => PureCast(cast, model),
        _ => PureCreation(expression, model),
    };

    private static bool PureCast(CastExpressionSyntax cast, ModelQueries model) =>
        model.Type(cast) is { IsReferenceType: true }
        && model.Type(cast.Expression) is null or { IsReferenceType: true }
        && Pure(cast.Expression, model);

    private static bool PureCreation(ExpressionSyntax expression, ModelQueries model) => expression switch
    {
        ImplicitArrayCreationExpressionSyntax implicitArray => PureElements(implicitArray.Initializer, model),
        ArrayCreationExpressionSyntax { Initializer: { } initializer } array =>
            OmittedSizes(array) && PureElements(initializer, model),
        ObjectCreationExpressionSyntax creation => PureObject(creation, model),
        _ => false,
    };

    private static bool PureElements(InitializerExpressionSyntax initializer, ModelQueries model) =>
        initializer.Expressions.All(element => Pure(element, model));

    private static bool OmittedSizes(ArrayCreationExpressionSyntax array) =>
        array.Type.RankSpecifiers.All(rank => rank.Sizes.All(size => size is OmittedArraySizeExpressionSyntax));

    private static bool PureObject(ObjectCreationExpressionSyntax creation, ModelQueries model) =>
        creation.ArgumentList is not { Arguments.Count: > 0 }
        && model.Type(creation) is INamedTypeSymbol { IsReferenceType: true } type
        && IsFrameworkCollection(type)
        && PureInitializer(creation, type, model);

    private static bool IsFrameworkCollection(INamedTypeSymbol type) =>
        type.ContainingNamespace.ToDisplayString() == "System.Collections.Generic"
        && type.Locations.All(location => !location.IsInSource);

    private static bool PureInitializer(
        ObjectCreationExpressionSyntax creation, INamedTypeSymbol type, ModelQueries model) =>
        creation.Initializer is not { Expressions: { Count: > 0 } expressions }
        || IsFrameworkList(type, model)
        && expressions.All(element => element is not AssignmentExpressionSyntax && Pure(element, model)
            && Converts(element, type, model));

    private static bool Converts(ExpressionSyntax element, INamedTypeSymbol list, ModelQueries model) =>
        model.Classify(element, list.TypeArguments[0]) is { IsImplicit: true, IsUserDefined: false };

    private static bool IsFrameworkList(INamedTypeSymbol type, ModelQueries model) =>
        SymbolEqualityComparer.Default.Equals(
            model.Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1"), type.OriginalDefinition);
}
