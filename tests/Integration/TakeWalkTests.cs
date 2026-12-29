using Xunit;

namespace LinqLite.Integration.Tests;

// Behind a Take the walk asks for no element past the limit, as System.Linq tests the limit before MoveNext.
public sealed class TakeWalkTests
{
    [Theory]
    [InlineData("ImmutableHashSet")]
    [InlineData("ImmutableList")]
    public void ATakeOverAnImmutableCollectionTestsItsLimitBeforeTheNextElement(string type)
    {
        var source = $$"""
            using System;
            using System.Collections.Immutable;
            using System.Linq;

            foreach (var a in new[] { {{type}}.Create(1, 2, 3), {{type}}.Create(1), {{type}}<int>.Empty })
            {
                Console.WriteLine(a.Where(x => x > 0).Take(2).Count());
                Console.WriteLine(string.Join(",", a.Where(x => x > 1).Take(2).ToArray()));
                Console.WriteLine(a.Where(x => x > 0).Take(1).Sum());
            }
            """;

        var run = Harness.Run(source);

        Assert.Equal(Harness.Classic(source).Output, run.Output);
        var generated = string.Concat(run.GeneratedSources);
        Assert.Contains("enumerator.MoveNext()", generated, StringComparison.Ordinal);
        Assert.DoesNotContain(" in view)", generated, StringComparison.Ordinal);
    }
}
