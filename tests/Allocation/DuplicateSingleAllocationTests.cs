using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DuplicateSingleAllocationTests
{
    [Fact]
    public void DuplicateSingleDoesNotAllocateTwoExtraLargeElements()
    {
        const string source = """
            using System;
            using System.Linq;
            using System.Runtime.InteropServices;

            var items = new[] { 1, 2 };

            for (var i = 0; i < 100; i++) Run(items);

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 200; i++) Run(items);
            Console.WriteLine(GC.GetAllocatedBytesForCurrentThread() - before);

            static void Run(int[] a)
            {
                try
                {
                    _ = a.Select(static x => default(Wide))
                         .Single(static x => true);
                }
                catch (InvalidOperationException) { }
            }

            [StructLayout(LayoutKind.Sequential, Size = 8192)]
            public struct Wide { }
            """;

        var classic = Harness.Classic(source);
        var generated = Harness.Run(source);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        Assert.NotEmpty(generated.GeneratedSources);

        var baseline = long.Parse(classic.Output.Trim());
        var actual = long.Parse(generated.Output.Trim());

        Assert.True(actual <= baseline,
            $"Generated {actual} bytes, classic {baseline} bytes");
    }
}
