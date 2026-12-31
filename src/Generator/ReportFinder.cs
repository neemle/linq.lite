using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

// Materialised here: Roslyn guards the call of a step, not the enumeration of a sequence the step returns.
internal static class ReportFinder
{
    public static ImmutableArray<ChainReportEntry> FindAll(
        Compilation compilation,
        bool queries,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        Func<Compilation, ChainPlan, bool> renders,
        CancellationToken cancellationToken) =>
        [.. Entries(compilation, queries, planner, renders, cancellationToken)];

    private static IEnumerable<ChainReportEntry> Entries(
        Compilation compilation,
        bool queries,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        Func<Compilation, ChainPlan, bool> renders,
        CancellationToken cancellationToken) => SideBySide.Map(
            compilation.SyntaxTrees.SelectMany(tree => Candidates(compilation, tree, cancellationToken)),
            found => ChainClassifier.Contained(
                    () => Find(found.Model, found.Node, queries, planner, renders, cancellationToken)) is { } entry
                ? entry with
                {
                    Severity = entry.Outcome == ChainOutcome.Intercepted ? found.Intercepted : found.Refused,
                    SummarySeverity = found.Summary,
                }
                : null,
            cancellationToken)
        .OfType<ChainReportEntry>();

    private static IEnumerable<(SemanticModel Model, SyntaxNode Node, ReportDiagnostic Intercepted,
        ReportDiagnostic Refused, ReportDiagnostic Summary)> Candidates(
        Compilation compilation,
        SyntaxTree tree,
        CancellationToken cancellationToken)
    {
        var model = compilation.GetSemanticModel(tree);
        var intercepted = Severity(ReportDescriptors.InterceptedId);
        var refused = Severity(ReportDescriptors.RefusedId);
        var summary = Severity(ReportDescriptors.SummaryId);
        return tree.GetRoot(cancellationToken).DescendantNodesAndSelf()
            .Where(IsCandidate)
            .Select(node => (model, node, intercepted, refused, summary));

        ReportDiagnostic Severity(string id) => ReportSeverities.InTree(compilation, tree, id, cancellationToken);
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
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        Func<Compilation, ChainPlan, bool> renders,
        CancellationToken cancellationToken) => node switch
        {
            QueryExpressionSyntax query when queries => Walked(model, query, planner, renders, cancellationToken),
            QueryExpressionSyntax query => IsAbsorbedQuery(model, query, cancellationToken) ? null
                : ChainClassifier.Query(query),
            InvocationExpressionSyntax call => IsChainEnd(model, call, cancellationToken)
                && !(queries && QueryLinks.Takes(model, call, cancellationToken))
                ? ChainClassifier.Classify(model, ChainWalk.Of(model, call, cancellationToken, queries), planner,
                    cancellationToken, renders: renders)
                : null,
            _ => null,
        };

    private static ChainReportEntry? Walked(
        SemanticModel model,
        QueryExpressionSyntax query,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        Func<Compilation, ChainPlan, bool> renders,
        CancellationToken cancellationToken) =>
        !IsAbsorbedQuery(model, query, cancellationToken)
        && QueryLinks.Of(model, query, cancellationToken) is { } clauses
            ? ChainClassifier.Classify(model, ChainWalk.Of(model, query, clauses, cancellationToken), planner,
                cancellationToken, query, renders)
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
