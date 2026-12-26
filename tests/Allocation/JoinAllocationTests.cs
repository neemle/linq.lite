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

    private const string EmptyDriver = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var left = new string?[SIZE];
        for (var i = 0; i < SIZE; i++)
        {
            left[i] = i % 7 == 6 ? null : "k" + i;
        }

        var none = new string?[0];

        Run("group", () => J.Group(left, none));
        Run("group comparer", () => J.GroupBy(left, none));
        Run("group sequence", () => J.GroupSeen(left, none));
        Run("left", () => J.Left(left, none));
        Run("left comparer", () => J.LeftBy(left, none));
        Run("left sequence", () => J.LeftSeen(left, none));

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

    private const string EmptyChains = """
        static class J
        {
            public static int Group(string?[] a, string?[] b) =>
                a.GroupJoin(b, x => x, y => y, (x, y) => 1).Count();

            public static int GroupBy(string?[] a, string?[] b) =>
                a.GroupJoin(b, x => x, y => y, (x, y) => 1, StringComparer.Ordinal).Count();

            public static int GroupSeen(string?[] a, IEnumerable<string?> b) =>
                a.GroupJoin(b, x => x, y => y, (x, y) => 1).Count();

            public static int Left(string?[] a, string?[] b) =>
                a.LeftJoin(b, x => x, y => y, (x, y) => 1).Sum();

            public static int LeftBy(string?[] a, string?[] b) =>
                a.LeftJoin(b, x => x, y => y, (x, y) => 1, StringComparer.Ordinal).Sum();

            public static int LeftSeen(string?[] a, IEnumerable<string?> b) =>
                a.LeftJoin(b, x => x, y => y, (x, y) => 1).Sum();
        }

        """;

    private const string EmptyCalls = """
        static class J
        {
            public static int Group(string?[] a, string?[] b) =>
                Enumerable.Count(Enumerable.GroupJoin(a, b, x => x, y => y, (x, y) => 1));

            public static int GroupBy(string?[] a, string?[] b) =>
                Enumerable.Count(Enumerable.GroupJoin(a, b, x => x, y => y, (x, y) => 1, StringComparer.Ordinal));

            public static int GroupSeen(string?[] a, IEnumerable<string?> b) =>
                Enumerable.Count(Enumerable.GroupJoin(a, b, x => x, y => y, (x, y) => 1));

            public static int Left(string?[] a, string?[] b) =>
                Enumerable.Sum(Enumerable.LeftJoin(a, b, x => x, y => y, (x, y) => 1));

            public static int LeftBy(string?[] a, string?[] b) =>
                Enumerable.Sum(Enumerable.LeftJoin(a, b, x => x, y => y, (x, y) => 1, StringComparer.Ordinal));

            public static int LeftSeen(string?[] a, IEnumerable<string?> b) =>
                Enumerable.Sum(Enumerable.LeftJoin(a, b, x => x, y => y, (x, y) => 1));
        }

        """;

    // Each of the six chains is a join and a terminal.
    private const int EmptySites = 12;

    [Theory]
    [InlineData(3)]
    [InlineData(2000)]
    public void TheGroupAndLeftJoinsOverAnEmptyInnerArrayAllocateLessThanSystemLinq(int size)
    {
        var (generated, generatedRun) =
            FreshRuns.Least(Program(EmptyDriver, EmptyChains, size), "-p:Configuration=Release");
        var (linq, linqRun) = FreshRuns.Least(Program(EmptyDriver, EmptyCalls, size), "-p:Configuration=Release");

        Assert.Equal(
            EmptySites,
            generatedRun.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        Assert.Empty(linqRun.GeneratedFiles);
        AssertFewer(generated, linq);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(2000)]
    public void TheJoinsOverStringKeysAllocateLessThanSystemLinqFromTheFirstCall(int size)
    {
        var (generated, generatedRun) =
            FreshRuns.Least(Program(Driver, Chains, size), "-p:Configuration=Release");
        var (linq, linqRun) = FreshRuns.Least(Program(Driver, Calls, size), "-p:Configuration=Release");

        Assert.NotEmpty(generatedRun.GeneratedFiles);
        Assert.Empty(linqRun.GeneratedFiles);
        AssertFewer(generated, linq);
    }

    private static void AssertFewer(Dictionary<string, double> generated, Dictionary<string, double> linq)
    {
        Assert.Equal(linq.Keys.Order(), generated.Keys.Order());
        var report = string.Join(
            Environment.NewLine,
            linq.Keys.Select(row => row + " generated " + generated[row] + " system.linq " + linq[row]));
        TestContext.Current.TestOutputHelper?.WriteLine(report);
        Assert.All(linq.Keys, row => Assert.True(generated[row] < linq[row], report));
    }

    private static string Program(string driver, string chains, int size) =>
        (driver + chains).Replace("SIZE", size.ToString(), StringComparison.Ordinal);
}
