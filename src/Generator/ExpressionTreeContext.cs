using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ExpressionTreeContext
{
    public static bool Contains(SemanticModel model, SyntaxNode node, CancellationToken cancellationToken)
    {
        for (var child = node; child.Parent is { } parent; child = parent)
        {
            if (TakesAsTree(model, parent, child, cancellationToken))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TakesAsTree(
        SemanticModel model,
        SyntaxNode parent,
        SyntaxNode child,
        CancellationToken cancellationToken) => parent switch
        {
            AnonymousFunctionExpressionSyntax lambda =>
                IsTree(model.GetTypeInfo(lambda, cancellationToken).ConvertedType),
            JoinClauseSyntax join when child == join.InExpression => false,
            FromClauseSyntax { Parent: QueryExpressionSyntax } => false,
            OrderByClauseSyntax => false,
            QueryClauseSyntax clause => MayTakeTree(Operator(model, clause, cancellationToken)),
            SelectOrGroupClauseSyntax clause => MayTakeTree(Operator(model, clause, cancellationToken)),
            OrderingSyntax ordering => MayTakeTree(model.GetSymbolInfo(ordering, cancellationToken).Symbol),
            _ => false,
        };

    private static ISymbol? Operator(
        SemanticModel model,
        QueryClauseSyntax clause,
        CancellationToken cancellationToken) =>
        model.GetQueryClauseInfo(clause, cancellationToken).OperationInfo.Symbol;

    private static ISymbol? Operator(
        SemanticModel model,
        SelectOrGroupClauseSyntax clause,
        CancellationToken cancellationToken) =>
        model.GetSymbolInfo(clause, cancellationToken).Symbol
        ?? ResultSelectorOperator(model, clause, cancellationToken);

    private static ISymbol? ResultSelectorOperator(
        SemanticModel model,
        SelectOrGroupClauseSyntax clause,
        CancellationToken cancellationToken) =>
        clause.Parent is QueryBodySyntax { Clauses: [.., var last] } ? Operator(model, last, cancellationToken) : null;

    private static bool MayTakeTree(ISymbol? symbol) =>
        symbol is not IMethodSymbol method
        || method.Parameters.Any(parameter => parameter.IsParams || IsTree(parameter.Type));

    private static bool IsTree(ITypeSymbol? type) =>
        type is
        {
            TypeKind: TypeKind.Class,
            Name: "Expression" or "LambdaExpression",
            ContainingType: null,
            ContainingNamespace:
            {
                Name: "Expressions",
                ContainingNamespace:
                {
                    Name: "Linq",
                    ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true },
                },
            },
        };
}
