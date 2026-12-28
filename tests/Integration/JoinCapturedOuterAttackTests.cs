// Rule 803 FULL pass of LINQ-552, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class JoinCapturedOuterAttackTests
{
    [Fact]
    public void InnerKeySelectorCannotChangeTheAlreadyReadOuterElement()
    {
        const string source = """
            using System;
            using System.Linq;

            int[] outer = { 1 };
            int[] inner = { 1 };
            Console.WriteLine(outer.Join(inner, x => x, y => Change(outer, y), (x, y) => x + y).Sum());

            static int Change(int[] outer, int value)
            {
                outer[0] = 42;
                return value;
            }
            """;

        Parity.Intercepted(source);
    }
}
