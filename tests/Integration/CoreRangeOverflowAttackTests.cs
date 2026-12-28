// Rule 803 FULL pass of LINQ-454, round 1.
using System.Collections.Generic;
using System.Linq;
using LinqLite.Integration;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CoreRangeOverflowAttackTests
{
    [Fact]
    public void RangeArithmeticHasAnExplicitOverflowContext()
    {
        const string source = """
            using System;
            using System.Linq;

            Console.WriteLine(Enumerable.Range(1, 4).Where(x => x > 1).Count());
            """;

        var properties = new Dictionary<string, string>
        {
            ["LinqLiteEnabled"] = "true",
            ["LinqLiteEmbedded"] = "false",
            ["LinqLiteCore"] = "true",
        };
        var run = Harness.Generate(source, properties);

        Assert.NotEmpty(run.Sources);
        Assert.Empty(run.Sources.SelectMany(OverflowContexts.Inherited));
    }
}
