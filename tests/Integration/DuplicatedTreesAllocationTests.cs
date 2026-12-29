// Provenance: LINQ-378, FULL, round 1.
using System.Runtime.CompilerServices;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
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

        _ = MeasuredByALoopThatIsNotRecompiledWhileItRuns(compilation, tree, 4096, token);
        var (hits, allocated) = MeasuredByALoopThatIsNotRecompiledWhileItRuns(compilation, tree, 16384, token);

        Assert.Equal(0, hits);
        Assert.Equal(0L, allocated);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static (int Hits, long Allocated) MeasuredByALoopThatIsNotRecompiledWhileItRuns(
        Compilation compilation, SyntaxTree tree, int lookups, CancellationToken token)
    {
        var hits = 0;
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < lookups; i++)
        {
            if (IsDuplicated(compilation, tree, token))
            {
                hits++;
            }
        }

        return (hits, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsDuplicated(Compilation compilation, SyntaxTree tree, CancellationToken token) =>
        DuplicatedTrees.Of(compilation, token).Contains(tree);
}
