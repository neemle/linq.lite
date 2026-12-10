using System.Threading;
using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace LinqLite.Generator;

internal static class ChainFinder
{
    public static bool IsCandidate(SyntaxNode node, CancellationToken cancellationToken) =>
        node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member }
        && TerminalNames.TryGet(member.Name.Identifier.Text, out _);

    public static ChainPlan? Find(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var walk = ChainWalk.From((InvocationExpressionSyntax)context.Node);
        return walk is null ? null : PlanBuilder.Build(context.SemanticModel, walk, cancellationToken);
    }
}
