using Xunit;

namespace LinqLite.Integration.Tests;

// The joins over string keys against System.Linq's own bytes, each side in fresh Release processes that run no other
// chain: in a collectible load context the runtime charges a new type's statics to the call that asks for the type.
public sealed class JoinAllocationTests
{
    private const string Driver = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var left = new string?[SIZE];
        var right = new List<string?>(SIZE);
        for (var i = 0; i < SIZE; i++)
        {
            left[i] = i % 7 == 6 ? null : "k" + (i % (SIZE / 2 + 1));
        }

        for (var i = SIZE - 1; i >= 0; i--)
        {
            right.Add(left[i]);
        }

        Run("join", () => J.Inner(left, right));
        Run("leftjoin", () => J.Left(left, right));
        Run("rightjoin", () => J.Right(left, right));
        Run("groupjoin", () => J.Group(left, right));
        Run("rightlist", () => J.Listed(left, right));

        static void Run(string name, Func<int> call)
        {
            for (var turn = 0; turn < 2; turn++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                call();
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Console.WriteLine(name + (turn == 0 ? " first|" : " later|") + bytes);
            }
        }

        """;

    private const string Chains = """
        static class J
        {
            public static int Inner(string?[] a, List<string?> b) => a.Join(b, x => x, y => y, (x, y) => 1).Count();

            public static int Left(string?[] a, List<string?> b) =>
                a.LeftJoin(b, x => x, y => y, (x, y) => 1).Sum();

            public static int Right(string?[] a, List<string?> b) =>
                a.RightJoin(b, x => x, y => y, (x, y) => 1).Count();

            public static int Group(string?[] a, List<string?> b) =>
                a.GroupJoin(b, x => x, y => y, (x, y) => 1).Count();

            public static int Listed(string?[] a, List<string?> b) =>
                a.RightJoin(b, x => x, y => y, (x, y) => y).ToList().Count;
        }

        """;

    private const string Calls = """
        static class J
        {
            public static int Inner(string?[] a, List<string?> b) =>
                Enumerable.Count(Enumerable.Join(a, b, x => x, y => y, (x, y) => 1));

            public static int Left(string?[] a, List<string?> b) =>
                Enumerable.Sum(Enumerable.LeftJoin(a, b, x => x, y => y, (x, y) => 1));

            public static int Right(string?[] a, List<string?> b) =>
                Enumerable.Count(Enumerable.RightJoin(a, b, x => x, y => y, (x, y) => 1));

            public static int Group(string?[] a, List<string?> b) =>
                Enumerable.Count(Enumerable.GroupJoin(a, b, x => x, y => y, (x, y) => 1));

            public static int Listed(string?[] a, List<string?> b) =>
                Enumerable.ToList(Enumerable.RightJoin(a, b, x => x, y => y, (x, y) => y)).Count;
        }

        """;

    [Theory]
    [InlineData(3)]
    [InlineData(2000)]
    public void TheJoinsOverStringKeysAllocateLessThanSystemLinqFromTheFirstCall(int size)
    {
        var (generated, generatedRun) = FreshRuns.Least(Program(Chains, size), "-p:Configuration=Release");
        var (linq, linqRun) = FreshRuns.Least(Program(Calls, size), "-p:Configuration=Release");

        Assert.NotEmpty(generatedRun.GeneratedFiles);
        Assert.Empty(linqRun.GeneratedFiles);
        Assert.Equal(linq.Keys.Order(), generated.Keys.Order());
        var report = string.Join(
            Environment.NewLine,
            linq.Keys.Select(row => row + " generated " + generated[row] + " system.linq " + linq[row]));
        TestContext.Current.TestOutputHelper?.WriteLine(report);
        Assert.All(linq.Keys, row => Assert.True(generated[row] < linq[row], report));
    }

    private static string Program(string chains, int size) =>
        (Driver + chains).Replace("SIZE", size.ToString(), StringComparison.Ordinal);
}
