using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: item LINQ-251, rule 803 pass FULL, round 1 (finding F251-3).
public sealed class WrapperRefusalPrecedenceAttackTests
{
    [Theory]
    [InlineData("Append")]
    [InlineData("Prepend")]
    public void AnUnsupportedConcatOperandFailsBehindAnItemTheTableTakes(
        string operation)
    {
        var source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Console.WriteLine(G.Run(
                new[] { 1 }, 2, new[] { 3 }));

            static class G
            {
                public static int Run<T>(
                    T[] items,
                    T item,
                    IEnumerable<T> other) =>
                    items.{{operation}}(item).Concat(other).Count();
            }
            """;

        Parity.Untouched(source);

        var entry = Assert.Single(
            ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(operation + ".Concat.Count", entry.Chain);
        Assert.Equal("LinkOutsideUnitTable", entry.Reason);
        Assert.Equal("Concat", entry.Link);
    }

    [Theory]
    [InlineData("AW")]
    [InlineData("PW")]
    public void EmitterReportsTheWhereBehindAnItemTheTableTakes(
        string chain)
    {
        var plan = EmitterPlans.Generic(chain, TerminalKind.Count);

        var result = Emitter.Check(plan);

        Assert.False(result.Accepted);
        Assert.Equal(
            RefusalReason.LinkOutsideUnitTable,
            result.Refusal);
        Assert.Equal(1, result.FailingLink);
    }
}
