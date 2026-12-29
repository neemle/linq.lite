using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratorLoadsTests
{
    [Fact]
    public void GeneratorAddsNoSourceWhereThereIsNoChain()
    {
        const string source = """
            using System;
            using System.Linq;

            int[] a = [1, 2, 3, 4, 5, 6];
            Func<int, bool> p = x => x % 2 == 0;
            Console.WriteLine(a.Length + a.Where(p).CountBy(x => x).LongCount());
            """;
        int[] values = [1, 2, 3, 4, 5, 6];
        Func<int, bool> even = x => x % 2 == 0;

        var result = Harness.Run(source);

        Assert.Equal(1, result.GeneratorsRun);
        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.GeneratedSources);
        var counted = values.Length + values.Where(even).CountBy(x => x).LongCount();
        Assert.Equal(counted + Environment.NewLine, result.Output);
    }
}
