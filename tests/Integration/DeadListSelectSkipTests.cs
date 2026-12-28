// Rule 803 attack test: item LINQ-248, pass FULL, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DeadListSelectSkipTests
{
    [Fact]
    public void ListSelectSkipCompilesAndMatchesLinq()
    {
        Parity.Intercepted("""
            using System;
            using System.Collections.Generic;
            using System.Linq;

            var values = new List<int> { 1, 2, 3 };
            Console.WriteLine(values.Select(x => x * 2).Skip(0).Last());
            """);
    }
}
