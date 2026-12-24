using Xunit;

namespace LinqLite.Integration.Tests;

// Provenance: item LINQ-251, rule 803 pass FULL, round 2 (finding F251-7).
public sealed class WrapperForeignThrowAllocationAttackTests
{
    [Theory]
    [InlineData("Append")]
    [InlineData("Prepend")]
    public void AThrowingForeignCountNeverCostsMoreThanSystemLinq(
        string operation)
    {
        var source = $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Runtime.CompilerServices;

            List<int> values = new Foreign { 1, 2 };

            for (int depth = 0; depth <= 32; depth++)
            {
                long generated = Probe.Least(values, depth, true);
                long reference = Probe.Least(values, depth, false);

                if (generated > reference)
                {
                    Console.WriteLine(
                        depth + " " + generated + " " + reference);
                }
            }

            sealed class Foreign : List<int>, ICollection<int>
            {
                int ICollection<int>.Count =>
                    throw new InvalidOperationException();
            }

            static class Probe
            {
                static readonly Func<List<int>, int, IEnumerable<int>> Linked = Enumerable.{{operation}};

                static readonly Func<IEnumerable<int>, int> Counted = Enumerable.Count;

                [MethodImpl(MethodImplOptions.NoInlining)]
                static int Call(List<int> values, int depth, bool fluent)
                {
                    if (depth != 0)
                    {
                        return Call(values, depth - 1, fluent) + 1;
                    }

                    return fluent
                        ? values.{{operation}}(3).Count()
                        : Counted(Linked(values, 3));
                }

                [MethodImpl(MethodImplOptions.NoInlining)]
                static void Run(List<int> values, int depth, bool fluent)
                {
                    try
                    {
                        Call(values, depth, fluent);
                    }
                    catch (InvalidOperationException)
                    {
                        return;
                    }

                    throw new Exception("Expected Count to throw");
                }

                public static long Least(
                    List<int> values,
                    int depth,
                    bool fluent)
                {
                    for (int i = 0; i < 32; i++)
                    {
                        Run(values, depth, fluent);
                    }

                    long least = long.MaxValue;

                    for (int i = 0; i < 32; i++)
                    {
                        long before = GC.GetAllocatedBytesForCurrentThread();
                        Run(values, depth, fluent);
                        long bytes =
                            GC.GetAllocatedBytesForCurrentThread() - before;

                        least = Math.Min(least, bytes);
                    }

                    return least;
                }
            }
            """;

        var result = Harness.Run(source);

        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        Assert.NotEmpty(result.GeneratedSources);
        Assert.Equal(string.Empty, result.Output);
    }
}
