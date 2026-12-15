using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReentrantResultIsolationTests
{
    [Fact]
    public void ReentrantSingleOrDefaultKeepsResultsIsolated()
    {
        const string source = """
            using System;
            using System.Linq;

            var outer = new object();
            var inner = new object();
            var other = new object();

            for (var i = 0; i < 100; i++)
            {
                var result = Run(new[] { outer, other }, x =>
                {
                    if (ReferenceEquals(x, outer)) return true;

                    var nested = Run(new[] { inner }, _ => true);
                    if (!ReferenceEquals(nested, inner))
                        throw new Exception("Nested result leaked");

                    return false;
                });

                if (!ReferenceEquals(result, outer))
                    throw new Exception("Outer result overwritten");

                if (Run(new[] { inner }, _ => false) is not null)
                    throw new Exception("Stale pooled result");
            }

            Console.WriteLine("isolated");

            static T? Run<T>(T[] a, Func<T, bool> q)
                => a.Select(x => x).Where(x => true).SingleOrDefault(q);
            """;

        var run = Parity.Intercepted(source);

        Assert.Null(run.Failure);
        Assert.Equal("isolated", run.Output.Trim());
        Assert.Contains("Carrier<T0, T1>", Assert.Single(run.GeneratedSources),
            StringComparison.Ordinal);
    }
}
