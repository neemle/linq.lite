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
    public static ChainPlan? FindQuery(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var end = (InvocationExpressionSyntax)context.Node;
        var walk = ChainWalk.Of(context.SemanticModel, end, cancellationToken, queries: true);
        return walk.HasClauses ? PlanBuilder.Build(context.SemanticModel, walk, cancellationToken) : null;
    }

    public static ChainPlan? Find(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var walk = ChainWalk.Of(context.SemanticModel, (InvocationExpressionSyntax)context.Node, cancellationToken);
        return PlanBuilder.Build(context.SemanticModel, walk, cancellationToken);
    }
}
