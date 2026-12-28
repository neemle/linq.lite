// Rule 803 FULL pass of LINQ-667, round 1.
using System;
using System.Collections.Generic;
using System.Linq;
using LinqLite.Integration;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WindowTextGrowthAttackTests
{
    [Fact]
    public void CountedWindowsDoNotRepeatAccumulatedBounds()
    {
        const int pairs = 40;
        var links = string.Concat(Enumerable.Repeat(".Take(n).Skip(n)", pairs));
        var source = """
            using System.Linq;

            public static class Program
            {
                public static void Main() { }

                public static int Query(int[] source, int n) =>
                    source.Where(x => x > 0)
            """ + links + """
                    .Count();
            }
            """;

        var properties = new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "true",
            ["LinqLiteEmbedded"] = "false",
            ["LinqLiteCore"] = "true",
        };

        var generated = Harness.Generate(source, properties);
        Assert.Contains(generated.Sources, text => text.Contains(" Walk(", StringComparison.Ordinal));

        var maxCalls = generated.Sources.Sum(
            text => text.Split(".Max(", StringSplitOptions.None).Length - 1);

        Assert.True(maxCalls <= pairs * 10, $"Generated {maxCalls} Max calls for {pairs} count pairs.");
    }
}
