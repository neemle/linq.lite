using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ReportFinder
{
    // Materialised here: Roslyn guards the call of a step, not the enumeration of a sequence the step returns.
    public static ImmutableArray<ChainReportEntry> FindAll(
        Compilation compilation,
        bool queries,
        CancellationToken cancellationToken) => [.. Entries(compilation, queries, cancellationToken)];

    private static IEnumerable<ChainReportEntry> Entries(
        Compilation compilation,
        bool queries,
        CancellationToken cancellationToken)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            var intercepted = Severity(ReportDescriptors.InterceptedId);
            var refused = Severity(ReportDescriptors.RefusedId);
            var summary = Severity(ReportDescriptors.SummaryId);
            foreach (var entry in tree.GetRoot(cancellationToken).DescendantNodesAndSelf()
                .Where(IsCandidate)
                .Select(node => Find(model, node, queries, cancellationToken))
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
            Expression: MemberAccessExpressionSyntax or MemberBindingExpressionSyntax or SimpleNameSyntax
        };

    private static ChainReportEntry? Find(
        SemanticModel model,
        SyntaxNode node,
        bool queries,
        CancellationToken cancellationToken) => node switch
        {
            QueryExpressionSyntax query when queries => Walked(model, query, cancellationToken),
            QueryExpressionSyntax query => IsAbsorbedQuery(model, query, cancellationToken) ? null
                : ChainClassifier.Query(query),
            InvocationExpressionSyntax call => IsChainEnd(model, call, cancellationToken)
                && !(queries && QueryLinks.Takes(model, call, cancellationToken))
                ? ChainClassifier.Classify(
                    model, ChainWalk.Of(model, call, cancellationToken, queries), cancellationToken)
                : null,
            _ => null,
        };

    // With the patch step a query no call consumes is the end of its own chain, and one of another provider is none.
    private static ChainReportEntry? Walked(
        SemanticModel model,
        QueryExpressionSyntax query,
        CancellationToken cancellationToken) =>
        !IsAbsorbedQuery(model, query, cancellationToken)
        && QueryLinks.Of(model, query, cancellationToken) is { } clauses
            ? ChainClassifier.Classify(
                model, ChainWalk.Of(model, query, clauses, cancellationToken), cancellationToken, query)
            : null;

    internal static bool IsChainEnd(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        ReportSyntax.IsEnumerableCall(model, call, cancellationToken) && !IsAbsorbed(model, call, cancellationToken);

    private static bool IsAbsorbed(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        ((ChainWalk.IsOperatorCall(model, call, cancellationToken)
            || OpenedRoot.Of(model, call, cancellationToken) is not null)
        && LinkSource.IsConsumed(model, call, cancellationToken))
        || (PlanRoot.IsCall(model, call, cancellationToken)
            && (LinkSource.IsConsumed(model, ReportSyntax.Outermost(call), cancellationToken)
                || IsConcatOperand(model, call, cancellationToken)));

    private static bool IsConcatOperand(SemanticModel model, InvocationExpressionSyntax call,
        CancellationToken cancellationToken) =>
        ReportSyntax.Outermost(call).Parent
            is ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax consumer } }
        && ChainWalk.IsOperatorCall(model, consumer, cancellationToken)
        && LinkName.Of(consumer) == nameof(Emit.OperatorKind.Concat);

    private static bool IsAbsorbedQuery(SemanticModel model, QueryExpressionSyntax query,
        CancellationToken cancellationToken) =>
        LinkSource.IsConsumed(model, ReportSyntax.Outermost(query), cancellationToken);
}
