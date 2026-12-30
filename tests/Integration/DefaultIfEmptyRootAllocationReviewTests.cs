// Rule 803 FULL pass of LINQ-529, round 2.
using LinqLite.Integration;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DefaultIfEmptyRootAllocationReviewTests
{
    [Fact]
    public void ListDefaultIfEmptyCountAllocatesNoBytesAfterWarmup()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            List<int> items = new() { 1, 2, 3 };
            for (int i = 0; i < 100; i++) Run(items);

            long before = GC.GetAllocatedBytesForCurrentThread();
            int result = Run(items);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            GC.KeepAlive(result);
            Console.WriteLine(bytes);

            static int Run(List<int> items) => items.DefaultIfEmpty().Count();
            """;

        var run = Harness.Report(source);

        Assert.Empty(run.Result.Diagnostics);
        Assert.Equal("0", run.Result.Output.Trim());
    }
}
