// Rule 803 FULL pass of LINQ-430, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptyGridArrayAttackTests
{
    [Fact]
    public void EmptyGridCastToArrayMatchesSystemLinqArrayIdentity()
    {
        Parity.Intercepted("""
            using System;
            using System.Linq;

            int[,] grid = new int[0, 2];
            int[] result = grid.Cast<int>().ToArray();
            Console.WriteLine(ReferenceEquals(result, Array.Empty<int>()));
            """);
    }
}
