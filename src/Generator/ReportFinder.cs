using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ReportFinder
{
    public static bool IsCandidate(SyntaxNode node, CancellationToken cancellationToken) =>
        node is QueryExpressionSyntax or InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax or MemberBindingExpressionSyntax
        };

    public static ChainReportEntry? Find(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var model = context.SemanticModel;
        return context.Node switch
        {
            QueryExpressionSyntax query => IsAbsorbedQuery(model, query, cancellationToken) ? null
                : ChainClassifier.Query(query),
            InvocationExpressionSyntax call => IsChainEnd(model, call, cancellationToken)
                ? ChainClassifier.Classify(model, ChainWalk.Of(model, call, cancellationToken), cancellationToken)
                : null,
            _ => null,
        };
    }

    private static bool IsChainEnd(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        ReportSyntax.IsEnumerableCall(model, call, cancellationToken) && !IsAbsorbed(model, call, cancellationToken);

    private static bool IsAbsorbed(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        ChainWalk.IsOperatorCall(model, call, cancellationToken)
        && ReportSyntax.IsReceiverOfEnumerableCall(model, call, cancellationToken);

    private static bool IsAbsorbedQuery(SemanticModel model, QueryExpressionSyntax query,
        CancellationToken cancellationToken) =>
        ReportSyntax.IsReceiverOfEnumerableCall(model, ReportSyntax.Outermost(query), cancellationToken);
}
