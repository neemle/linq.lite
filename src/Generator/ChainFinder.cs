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

    public static ChainPlan? Find(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var walk = ChainWalk.Of(context.SemanticModel, (InvocationExpressionSyntax)context.Node, cancellationToken);
        return PlanBuilder.Build(context.SemanticModel, walk, cancellationToken);
    }
}
