// Review provenance: LINQ-289, FULL pass, round 2.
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
        var returns = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Where(method => method.AttributeLists.SelectMany(list => list.Attributes)
                .Any(attribute => attribute.Name.ToString() == "InterceptsLocation"))
            .Select(method => method.Body?.Statements.OfType<ReturnStatementSyntax>().LastOrDefault())
            .Select(statement => statement?.Expression).ToArray();

        var branches = returns.OfType<ConditionalExpressionSyntax>().ToArray();
        Assert.NotEmpty(branches);
        var first = Assert.Single(returns.OfType<InvocationExpressionSyntax>(),
            call => call.Expression is GenericNameSyntax);
        var jitTags = new HashSet<string> { Tag(first) };

        foreach (var branch in branches)
        {
            var jit = Assert.IsType<InvocationExpressionSyntax>(branch.WhenTrue);
            var shared = Assert.IsType<InvocationExpressionSyntax>(branch.WhenFalse);
            Assert.Equal(Tag(first), Tag(shared));
            Assert.True(jitTags.Add(Tag(jit)));
            var slot = jit.ArgumentList.Arguments.Last();
            Assert.Equal(SyntaxKind.RefKeyword, slot.RefKindKeyword.Kind());
            Assert.Equal(slot.ToString(), shared.ArgumentList.Arguments.Last().ToString());
        }
    }

    private static string Tag(InvocationExpressionSyntax call) =>
        Assert.IsType<GenericNameSyntax>(call.Expression).TypeArgumentList.Arguments.Last().ToString();
}
