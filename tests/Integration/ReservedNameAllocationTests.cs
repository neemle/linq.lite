// Provenance: LINQ-376, FULL, round 1.
using System;
using System.Linq;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReservedNameAllocationTests
{
    [Fact]
    public void CachedCompilationChecksAvoidPerCallAllocations()
    {
        const int sites = 1024;

        var source = """
            using System;
            using System.Linq;

            int[] a = [1];

            """ + string.Concat(Enumerable.Repeat(
                "Console.WriteLine(a.Take(1).Count());\n", sites));

        var compilation = Harness.Compiled([source]).Output;
        var token = TestContext.Current.CancellationToken;

        var expected = ReservedNames.Taken(compilation, token);

        for (var i = 0; i < 128; i++)
        {
            _ = ReservedNames.Taken(compilation, token);
        }

        var matches = 0;
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < sites; i++)
        {
            if (ReservedNames.Taken(compilation, token) == expected)
            {
                matches++;
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(sites, matches);
        Assert.True(allocated < 4096,
            $"Cached checks allocated {allocated} bytes for {sites} calls.");
    }
}
