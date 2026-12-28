// LINQ-252 criterion 7: behind a dead Skip over a list select the walk holds the list enumerator's version check.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IteratorSelectListMutationTests
{
    [Fact]
    public void AListThatGrowsInsideTheFilterEndsAsSystemLinqEndsIt()
    {
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;

            foreach (var a in new[] { int.MinValue, -1, 0, 1 })
            {
                foreach (var b in new[] { 0, 1 })
                {
                    var list = new List<int> { 1, 2, 3 };
                    var seen = new List<int>();
                    try
                    {
                        var count = list.Select(x => x + 10)
                            .Skip(a)
                            .Where(x =>
                            {
                                seen.Add(x);
                                if (x == 12)
                                {
                                    list.Add(9);
                                }

                                return true;
                            })
                            .Skip(b)
                            .Select(x => x * 2)
                            .Count();
                        Console.WriteLine($"{a},{b}={count} [{string.Join(",", seen)}]");
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine($"{a},{b}!{e.GetType().Name} [{string.Join(",", seen)}]");
                    }
                }
            }
            """;

        Parity.Intercepted(source, links: 6);
    }
}
