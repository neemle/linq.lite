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
    public static ImmutableArray<ChainReportEntry> FindAll(Compilation compilation,
        CancellationToken cancellationToken) => [.. Entries(compilation, cancellationToken)];

    private static IEnumerable<ChainReportEntry> Entries(Compilation compilation, CancellationToken cancellationToken)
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
            Expression: MemberAccessExpressionSyntax or MemberBindingExpressionSyntax or SimpleNameSyntax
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
