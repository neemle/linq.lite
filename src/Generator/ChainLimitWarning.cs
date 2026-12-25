using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using CodeLocation = Microsoft.CodeAnalysis.Location;

namespace LinqLite.Generator;

// LQL0100 is in a tree so a pragma silences it; off means no symbol read; one model per tree binds a chain once.
internal static class ChainLimitWarning
{
    public static void Register(
        IncrementalGeneratorInitializationContext context,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner)
    {
        var settings = GeneratorSettings.Of(context);
        var chains = context.SyntaxProvider
            .CreateSyntaxProvider(IsCandidate, static (candidate, _) => (InvocationExpressionSyntax)candidate.Node)
            .Combine(settings)
            .Where(static pair => pair.Right.Active)
            .Select(static (pair, _) => pair.Left)
            .Collect()
            .Combine(context.CompilationProvider)
            .SelectMany((pair, cancellationToken) => FindAll(pair.Right, pair.Left, planner, cancellationToken))
            .WithTrackingName(ReportTrackingNames.LongChains);
        context.RegisterSourceOutput(chains, Report);
    }

    private static bool IsCandidate(SyntaxNode node, CancellationToken cancellationToken)
    {
        var current = node as InvocationExpressionSyntax;
        for (var call = 0; current is not null && call < ChainLimit.CallsBeforeTheLast; call++)
        {
            current = Previous(current);
        }

        return current is not null && Previous(current) is not null;
    }

    private static InvocationExpressionSyntax? Previous(InvocationExpressionSyntax call) =>
        LinkSource.Receiver(call) as InvocationExpressionSyntax
        ?? LinkSource.Argument(call) as InvocationExpressionSyntax;

    private static ImmutableArray<(SyntaxTree Tree, TextSpan Span, int Calls)> FindAll(
        Compilation compilation,
        ImmutableArray<InvocationExpressionSyntax> candidates,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        CancellationToken cancellationToken) => [.. Chains(compilation, candidates, planner, cancellationToken)];

    private static IEnumerable<(SyntaxTree Tree, TextSpan Span, int Calls)> Chains(
        Compilation compilation,
        ImmutableArray<InvocationExpressionSyntax> candidates,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        CancellationToken cancellationToken)
    {
        foreach (var tree in candidates.GroupBy(candidate => candidate.SyntaxTree))
        {
            var model = compilation.GetSemanticModel(tree.Key);
            foreach (var chain in tree.Select(candidate => ChainClassifier.Contained(
                    () => Find(model, candidate, planner, cancellationToken)))
                .Where(chain => chain is not null))
            {
                yield return chain!.Value;
            }
        }
    }

    private static (SyntaxTree Tree, TextSpan Span, int Calls)? Find(
        SemanticModel model,
        InvocationExpressionSyntax end,
        Func<SemanticModel, ChainWalk, CancellationToken, PlanAttempt> planner,
        CancellationToken cancellationToken)
    {
        if (!ReportFinder.IsChainEnd(model, end, cancellationToken))
        {
            return null;
        }

        var walk = ChainWalk.Of(model, end, cancellationToken);
        return ChainLimit.IsExceededBy(model, walk, cancellationToken)
            && ChainClassifier.Classify(model, walk, planner, cancellationToken).Reason == RefusalReason.ChainTooLong
                ? (end.SyntaxTree, end.Span, walk.Links.Length - 1)
                : null;
    }

    private static void Report(SourceProductionContext context, (SyntaxTree Tree, TextSpan Span, int Calls) chain) =>
        context.ReportDiagnostic(Diagnostic.Create(
            ReportDescriptors.ChainTooLong,
            CodeLocation.Create(chain.Tree, chain.Span),
            chain.Calls,
            ChainLimit.CallsBeforeTheLast));
}
