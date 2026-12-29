// Provenance: LINQ-378, FULL, round 1.
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DuplicatedTreesCancellationTests
{
    [Fact]
    public void CancelledColdLookupWithDistinctLengthsStops()
    {
        var sources = Enumerable.Range(0, 256)
            .Select(i => $"class C{i:D3} {{ }}" + new string(' ', i))
            .ToArray();

        var original = Harness.Compiled(sources).Output;
        var trees = original.SyntaxTrees
            .GroupBy(tree => tree.Length)
            .Select(group => group.First())
            .ToArray();

        var compilation = original.RemoveAllSyntaxTrees()
            .AddSyntaxTrees(trees);

        Assert.True(trees.Length >= 256);

        Assert.ThrowsAny<OperationCanceledException>(
            () => DuplicatedTrees.Of(
                compilation,
                new CancellationToken(canceled: true)));
    }
}
