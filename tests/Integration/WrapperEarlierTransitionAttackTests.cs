using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: item LINQ-251, rule 803 pass FULL, round 2 (finding F251-6).
public sealed class WrapperEarlierTransitionAttackTests
{
    [Theory]
    [InlineData("Append")]
    [InlineData("Prepend")]
    public void AnEarlierUnsupportedTransitionWinsOverALaterBadOperand(
        string operation)
    {
        var source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            Console.WriteLine(G.Run(
                new[] { 1, 2 }, 3, new[] { 4 }));

            static class G
            {
                public static int Run<T>(
                    T[] items,
                    T item,
                    IEnumerable<T> other) =>
                    items.Select(x => x)
                        .Where((x, i) => true)
                        .Take(1)
                        .{{operation}}(item)
                        .Concat(other)
                        .Count();
            }
            """;

        Parity.Untouched(source);

        var entry = Assert.Single(
            ReportReader.Chains(Harness.Report(source).Report));

        Assert.Equal(
            "Select.Where.Take." + operation + ".Concat.Count",
            entry.Chain);
        Assert.Equal("LinkOutsideUnitTable", entry.Reason);
        Assert.Equal(operation, entry.Link);
    }
}
