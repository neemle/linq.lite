// Review provenance: LINQ-289, FULL pass, round 2.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SharedTerminalDispatchTests
{
    [Theory]
    [InlineData("two sites in one file")]
    [InlineData("generic methods with differently named type parameters")]
    public void TerminalTagsSplitOnlyTheDynamicCodePath(string name)
    {
        var row = ShapeSharingPrograms.Shared.Single(candidate => candidate.Name == name);
        var run = Parity.Intercepted(ShapeSharingPrograms.Source(row.Statements));
        var cancel = TestContext.Current.CancellationToken;
        var root = CSharpSyntaxTree.ParseText(Assert.Single(run.GeneratedSources), cancellationToken: cancel)
            .GetRoot(cancel);
        var bodies = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(method => method.AttributeLists.SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString() == "InterceptsLocation"))
            .Select(method => method.Body!).ToArray();

        var branches = bodies.SelectMany(body => body.DescendantNodes(Runs).OfType<IfStatementSyntax>())
            .Where(test => test.Condition.ToString().EndsWith(".IsDynamicCodeSupported", StringComparison.Ordinal))
            .ToArray();
        Assert.NotEmpty(branches);
        var first = Assert.Single(bodies.Except(branches.Select(Holder)).SelectMany(Tagged));
        var jitTags = new HashSet<string> { Tag(first) };

        foreach (var branch in branches)
        {
            var jit = Assert.Single(Tagged(branch));
            var statements = ((BlockSyntax)branch.Parent!).Statements;
            var shared = Assert.Single(Tagged(statements[statements.IndexOf(branch) + 1]));
            Assert.Equal(Tag(first), Tag(shared));
            Assert.True(jitTags.Add(Tag(jit)));
            var slot = jit.ArgumentList.Arguments.Last();
            Assert.Equal(SyntaxKind.RefKeyword, slot.RefKindKeyword.Kind());
            Assert.Equal(slot.ToString(), shared.ArgumentList.Arguments.Last().ToString());
        }
    }

    // The stand-down under the size-optimised System.Linq calls a body of its own.
    private static bool Runs(SyntaxNode node) => node is not IfStatementSyntax guard
        || !guard.Condition.ToString().StartsWith("Mode.IsSizeOptimized", StringComparison.Ordinal);

    private static BlockSyntax Holder(IfStatementSyntax branch) =>
        branch.Ancestors().OfType<MethodDeclarationSyntax>().First().Body!;

    private static IEnumerable<InvocationExpressionSyntax> Tagged(SyntaxNode node) =>
        node.DescendantNodesAndSelf(Runs).Where(Runs).OfType<ReturnStatementSyntax>()
            .Select(statement => statement.Expression).OfType<InvocationExpressionSyntax>()
            .Where(call => call.Expression is GenericNameSyntax);

    private static string Tag(InvocationExpressionSyntax call) =>
        Assert.IsType<GenericNameSyntax>(call.Expression).TypeArgumentList.Arguments.Last().ToString();
}
