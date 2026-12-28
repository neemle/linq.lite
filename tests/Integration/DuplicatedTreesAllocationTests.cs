// Provenance: LINQ-378, FULL, round 1.
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DuplicatedTreesAllocationTests
{
    [Fact]
    public void WarmDuplicateLookupsDoNotAllocatePerLink()
    {
        var compilation = Harness.Compiled(
            new[] { "class First { }", "class Other { }" }).Output;
        var tree = compilation.SyntaxTrees.First();
        var token = TestContext.Current.CancellationToken;

        for (var i = 0; i < 4096; i++)
        {
            _ = DuplicatedTrees.Of(compilation, token).Contains(tree);
        }

        var hits = 0;
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 16384; i++)
        {
            if (DuplicatedTrees.Of(compilation, token).Contains(tree))
            {
                hits++;
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, hits);
        Assert.Equal(0L, allocated);
    }
}
