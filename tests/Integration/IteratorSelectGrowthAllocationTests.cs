// Provenance: LINQ-252, FULL, round 1.
using System;
using System.Collections.Generic;
using System.Linq;
using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IteratorSelectGrowthAllocationTests
{
    private static readonly Func<
        RootKind, IReadOnlyList<OperatorKind>, object?> BuildTree =
        typeof(UnitTable).Assembly
            .GetType("LinqLite.Emit.SkipTree", throwOnError: true)!
            .GetMethod("Of", new[]
            {
                typeof(RootKind),
                typeof(IReadOnlyList<OperatorKind>)
            })!
            .CreateDelegate<Func<
                RootKind, IReadOnlyList<OperatorKind>, object?>>();

    [Fact]
    public void EqualIncreasesInChainDepthHaveComparableAllocationCosts()
    {
        var small = Measure(2);
        var medium = Measure(5);
        var large = Measure(8);

        var firstIncrease = medium - small;
        var secondIncrease = large - medium;

        Assert.True(
            secondIncrease <= firstIncrease + 1024,
            $"Allocated bytes at depths 2, 5, 8: " +
            $"{small}, {medium}, {large}. " +
            $"Increases: {firstIncrease}, {secondIncrease}.");
    }

    private static long Measure(int depth)
    {
        var operators = new List<OperatorKind>();

        for (var i = 0; i < depth; i++)
        {
            operators.Add(OperatorKind.Where);
            operators.Add(OperatorKind.Take);
            operators.Add(OperatorKind.Select);
        }

        operators.Add(OperatorKind.Where);
        operators.Add(OperatorKind.Skip);
        operators.Add(OperatorKind.Select);

        var stages = string.Concat(Enumerable.Repeat(
            ".Where(x => x > 0).Take(3).Select(x => x + 1)",
            depth));

        var source =
            "using System;\n" +
            "using System.Linq;\n" +
            "int[] data = { 1, 2, 3 };\n" +
            "int skip = 1;\n" +
            "Console.WriteLine(data" + stages +
            ".Where(x => x > 0).Skip(skip)" +
            ".Select(x => x + 1).Count());";

        Parity.Intercepted(source, links: operators.Count + 1);

        for (var i = 0; i < 10; i++)
        {
            Assert.NotNull(BuildTree(RootKind.Array, operators));
        }

        var minimum = long.MaxValue;

        for (var i = 0; i < 20; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var tree = BuildTree(RootKind.Array, operators);
            var allocated =
                GC.GetAllocatedBytesForCurrentThread() - before;

            GC.KeepAlive(tree);
            minimum = Math.Min(minimum, allocated);
        }

        return minimum;
    }
}
