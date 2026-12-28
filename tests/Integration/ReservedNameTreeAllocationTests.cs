// Provenance: LINQ-376, FULL, round 2.
using System.Reflection;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReservedNameTreeAllocationTests
{
    [Fact]
    public void UnchangedSyntaxTreesDoNotAllocateCallbacksOnCacheHits()
    {
        var token = TestContext.Current.CancellationToken;

        var mentions = typeof(ReservedNames)
            .GetMethod("Mentions", BindingFlags.NonPublic | BindingFlags.Static)!
            .CreateDelegate<Func<SyntaxTree, CancellationToken, bool>>();

        var trees = Enumerable.Range(0, 1024)
            .Select(i => CSharpSyntaxTree.ParseText(
                $"internal sealed class C{i} {{ }}",
                path: $"C{i}.cs",
                cancellationToken: token))
            .ToArray();

        foreach (var tree in trees)
        {
            Assert.False(mentions(tree, token));
        }

        var before = GC.GetAllocatedBytesForCurrentThread();

        foreach (var tree in trees)
        {
            _ = mentions(tree, token);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0L, allocated);
    }
}
