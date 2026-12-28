// Provenance: LINQ-252, FULL, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IteratorSelectFilteredSkipTests
{
    [Fact]
    public void AFilterMustNotEraseWhichSkipTheSecondSelectorCrossed()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            int[] data = { 1, 2, 3 };

            foreach (var (a, b) in new[]
            {
                (0, 1),
                (1, 0),
                (-1, 1),
                (int.MinValue, 1),
                (1, 1),
                (0, 0)
            })
            {
                var seen = new List<int>();

                int Map(int x)
                {
                    seen.Add(x);
                    return x * 2;
                }

                var count = data.Where(x => x > 0)
                    .Select(x => x + 10)
                    .Skip(a)
                    .Select(Map)
                    .Skip(b)
                    .Where(x => x > 0)
                    .Count();

                Console.WriteLine(
                    $"{a},{b}={count} [{string.Join(",", seen)}]");
            }
            """;

        Parity.Intercepted(source, links: 7);
    }
}
