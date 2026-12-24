using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ReportFinder
{
    public static IEnumerable<ChainReportEntry> FindAll(Compilation compilation, CancellationToken cancellationToken)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            var intercepted = Severity(ReportDescriptors.InterceptedId);
            var refused = Severity(ReportDescriptors.RefusedId);
            var summary = Severity(ReportDescriptors.SummaryId);
            foreach (var entry in tree.GetRoot(cancellationToken).DescendantNodesAndSelf()
                .Where(IsCandidate)
                .Select(node => Find(model, node, cancellationToken))
                .OfType<ChainReportEntry>())
            {
                yield return entry with
                {
                    Severity = entry.Outcome == ChainOutcome.Intercepted ? intercepted : refused,
                    SummarySeverity = summary,
                };
            }

            ReportDiagnostic Severity(string id) =>
                ReportSeverities.InTree(compilation, tree, id, cancellationToken);
        }
    }

    private static bool IsCandidate(SyntaxNode node) =>
        node is QueryExpressionSyntax or InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax or MemberBindingExpressionSyntax
        };

    private static ChainReportEntry? Find(SemanticModel model, SyntaxNode node, CancellationToken cancellationToken) =>
        node switch
        {
            QueryExpressionSyntax query => IsAbsorbedQuery(model, query, cancellationToken) ? null
                : ChainClassifier.Query(query),
            InvocationExpressionSyntax call => IsChainEnd(model, call, cancellationToken)
                ? ChainClassifier.Classify(model, ChainWalk.Of(model, call, cancellationToken), cancellationToken)
                : null,
            _ => null,
        };

    internal static bool IsChainEnd(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        ReportSyntax.IsEnumerableCall(model, call, cancellationToken) && !IsAbsorbed(model, call, cancellationToken);

    private static bool IsAbsorbed(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        (ChainWalk.IsOperatorCall(model, call, cancellationToken)
            || OpenedRoot.Of(model, call, cancellationToken) is not null)
        && ReportSyntax.IsReceiverOfEnumerableCall(model, call, cancellationToken);

    private static bool IsAbsorbedQuery(SemanticModel model, QueryExpressionSyntax query,
        CancellationToken cancellationToken) =>
        ReportSyntax.IsReceiverOfEnumerableCall(model, ReportSyntax.Outermost(query), cancellationToken);
}
