using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ChainFinder
{
    public static bool IsCandidate(SyntaxNode node, CancellationToken cancellationToken) =>
        node is InvocationExpressionSyntax
        {
            Expression: MemberAccessExpressionSyntax or MemberBindingExpressionSyntax or SimpleNameSyntax,
        } call
        && TerminalNames.TryGet(LinkName.Of(call), out _);

    public static bool IsQueryCandidate(SyntaxNode node, CancellationToken cancellationToken) =>
        IsCandidate(node, cancellationToken) && QuerySyntaxBelow.Of((InvocationExpressionSyntax)node);

    // The plan of a chain with its query walked as clause links, which only a build with the patch step uses.
    public static ChainPlan? FindQuery(
        SemanticModel model,
        InvocationExpressionSyntax end,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var walk = ChainWalk.Of(model, end, cancellationToken, queries: true);
        return walk.HasClauses ? PlanBuilder.Build(model, walk, cancellationToken) : null;
    }

    public static ImmutableArray<PlannedChain> FindAll(
        Compilation compilation,
        ImmutableArray<InvocationExpressionSyntax> candidates,
        Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> planner,
        CancellationToken cancellationToken) => [.. Plans(compilation, candidates, planner, cancellationToken)];

    private static IEnumerable<PlannedChain> Plans(
        Compilation compilation,
        ImmutableArray<InvocationExpressionSyntax> candidates,
        Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> planner,
        CancellationToken cancellationToken)
    {
        foreach (var tree in candidates.GroupBy(candidate => candidate.SyntaxTree))
        {
            var model = compilation.GetSemanticModel(tree.Key);
            foreach (var planned in tree.Select(candidate => Planned(planner, model, candidate, cancellationToken))
                .OfType<PlannedChain>())
            {
                yield return planned;
            }
        }
    }

    // A cancelled run is not a failure of the chain, so it stays cancelled.
    private static PlannedChain? Planned(
        Func<SemanticModel, InvocationExpressionSyntax, CancellationToken, ChainPlan?> planner,
        SemanticModel model,
        InvocationExpressionSyntax candidate,
        CancellationToken cancellationToken)
    {
        try
        {
            return planner(model, candidate, cancellationToken) is { } plan ? new PlannedChain(plan) : null;
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            return new PlannedChain(null, ChainFailure.Of(candidate, error));
        }
    }

    public static ChainPlan? Find(
        SemanticModel model,
        InvocationExpressionSyntax end,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return PlanBuilder.Build(model, ChainWalk.Of(model, end, cancellationToken), cancellationToken);
    }
}
