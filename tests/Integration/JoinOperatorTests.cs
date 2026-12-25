using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class JoinOperatorTests(ITestOutputHelper output)
{
    private const string Locals = """
        int[] ids = { 1, 2, 3, 2, 9 };
        List<int> many = new() { 2, 4, 2, 1, 7 };
        IEnumerable<int> Lazy(string name, int count)
        {
            Console.Write("open-" + name + " ");
            try
            {
                for (var i = 0; i < count; i++)
                {
                    Console.Write(name + i + " ");
                    yield return i;
                }
            }
            finally
            {
                Console.Write("closed-" + name + " ");
            }
        }

        Func<int, int> ok = x => { Console.Write("o" + x + " "); return x % 4; };
        Func<int, int> ik = x => { Console.Write("i" + x + " "); return x % 4; };
        Func<int, int, int> pair = (x, y) => { Console.Write("r" + x + "," + y + " "); return x * 100 + y; };
        Func<int, IEnumerable<int>, int> group = (x, ys) => x * 100 + ys.Sum() + ys.Count();
        IEqualityComparer<int> eq = new Logged();
        _ = (Func<object[]>)(() => new object[] { ids, many, ok, ik, pair, group, eq, Lazy("u", 0) });

        """;

    private const string Types = """

        sealed class Logged : IEqualityComparer<int>
        {
            public bool Equals(int x, int y)
            {
                Console.Write("e" + x + y + " ");
                return x % 3 == y % 3;
            }

            public int GetHashCode(int value)
            {
                Console.Write("h" + value + " ");
                return value % 3;
            }
        }

        """;

    private const string Keys = """

        readonly record struct Hashed(int Value)
        {
            public override int GetHashCode()
            {
                Console.Write("g" + Value + " ");
                return Value;
            }
        }

        sealed class Throwing : IEqualityComparer<int>
        {
            public bool Equals(int x, int y) => x == y;

            public int GetHashCode(int value) =>
                value == 3 ? throw new InvalidOperationException("hash") : value;
        }

        """;

    private const string Texts = """
        string?[] names = { "a", null, "B", "", "c", null, "a" };
        List<string?> named = new(names);
        string?[] others = { "b", "a", null, "A", "", "d", "a" };
        List<string?> otherList = new(others);
        string?[] silent = Array.Empty<string?>();
        IEnumerable<string?> Lazy(string tag)
        {
            Console.Write("open-" + tag + " ");
            try
            {
                foreach (var one in others)
                {
                    Console.Write(tag + one + " ");
                    yield return one;
                }
            }
            finally
            {
                Console.Write("closed-" + tag + " ");
            }
        }

        Func<string?, string?> ok = x => { Console.Write("o" + x + " "); return x; };
        Func<string?, string?> ik = x => { Console.Write("i" + x + " "); return x; };
        Func<string?, bool> w = x => { Console.Write("w" + x + " "); return x != "B"; };
        Func<string?, string?> s = x => { Console.Write("s" + x + " "); return x == "c" ? null : x; };
        Func<string?, string?, string> pair = (x, y) =>
        {
            Console.Write("r ");
            return (x ?? "-") + "|" + (y ?? "-");
        };
        Func<string?, IEnumerable<string?>, string> group = (x, ys) =>
            (x ?? "-") + ":" + string.Join(";", ys.Select(y => y ?? "-")) + "#" + ys.Count();
        IEqualityComparer<string?> loose = new Loose();
        _ = (Func<object[]>)(() => new object[] { names, named, others, otherList, silent, ok, ik, w, s, pair,
            group, loose, Lazy("u") });

        """;

    private const string Comparing = """

        sealed class Loose : IEqualityComparer<string?>
        {
            public bool Equals(string? x, string? y)
            {
                Console.Write("e" + x + "," + y + " ");
                return string.Equals(x, y, StringComparison.OrdinalIgnoreCase);
            }

            public int GetHashCode(string value)
            {
                Console.Write("h" + value + " ");
                return value.Length == 0 ? 0 : char.ToLowerInvariant(value[0]);
            }
        }

        """;

    private const string Keyed = """
        string?[] names = { "a", null, "B", "", "c", null, "a" };
        string?[] others = { "b", "a", null, "A", "", "d", "a" };

        """;

    private const string Referenced = """

        sealed record Named(int Value);

        """;

    private const string Measured = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        var left = Enumerable.Range(0, SIZE).Select(i => i % 7 == 6 ? null : "k" + (i % (SIZE / 2 + 1))).ToArray();
        var right = new List<string?>(left.Reverse());
        _ = EqualityComparer<string?>.Default;
        // The first chain of a process pays for what every later site shares, so it is not one of the joins.
        Run("control", () => J.Filtered(left));
        Run("join", () => J.Inner(left, right));
        Run("leftjoin", () => J.Left(left, right));
        Run("rightjoin", () => J.Right(left, right));
        Run("groupjoin", () => J.Group(left, right));
        Run("rightlist", () => J.Listed(left, right));

        static void Run(string name, Func<int> call)
        {
            for (var turn = 0; turn < 3; turn++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                call();
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Console.WriteLine(name + (turn == 0 ? " first" : " later" + turn) + "=" + bytes);
            }
        }

        static class J
        {
            public static int Filtered(string?[] a) => a.Where(x => x != null).Select(x => 1).Count();

            public static int Inner(string?[] a, List<string?> b) =>
                a.Join(b, x => x, y => y, (x, y) => 1).Count();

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

    private static readonly string[] TextTerminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".ElementAt(2)",
        ".ElementAtOrDefault(99)", ".ElementAt(-1)", ".ToList()", ".ToArray()", ".Contains(\"a|a\")",
        ".Where(x => x.Length > 2).Count()", ".Select(x => x + \"!\").ToList()",
        ".TakeWhile(x => x.Length < 9).ToList()", ".Aggregate((x, y) => x + y)",
    ];

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".ElementAt(2)",
        ".ElementAtOrDefault(99)", ".ElementAt(-1)", ".ToList()", ".ToArray()", ".Sum()", ".Where(p).Count()",
        ".Select(f).ToList()",
    ];

    [Theory]
    [InlineData("a", "Join(ids, ok, ik, pair)")]
    [InlineData("l", "Join(Lazy(\"j\", 6), ok, ik, pair)")]
    [InlineData("a.Where(p)", "Join(many, ok, ik, pair, eq)")]
    [InlineData("a", "Join(none, ok, ik, pair)")]
    [InlineData("a", "Join(fresh, ok, ik, pair)")]
    [InlineData("none", "Join(Lazy(\"j\", 3), ok, ik, pair)")]
    [InlineData("a", "LeftJoin(ids, ok, ik, pair)")]
    [InlineData("l.Select(f)", "LeftJoin(Lazy(\"j\", 2), ok, ik, pair, eq)")]
    [InlineData("a", "LeftJoin(none, ok, ik, pair)")]
    [InlineData("a", "GroupJoin(ids, ok, ik, group)")]
    [InlineData("l", "GroupJoin(Lazy(\"j\", 5), ok, ik, group, eq)")]
    [InlineData("ln", "GroupJoin(many, ok, ik, group)")]
    [InlineData("a", "LeftJoin(none, ok, ik, pair, eq)")]
    [InlineData("a", "GroupJoin(fresh, ok, ik, group, eq)")]
    [InlineData("a", "GroupJoin(new List<int>(), ok, ik, group, eq)")]
    [InlineData("a", "RightJoin(ids, ok, ik, pair)")]
    [InlineData("l", "RightJoin(Lazy(\"j\", 6), ok, ik, pair, eq)")]
    [InlineData("a.Where(p)", "RightJoin(many, ok, ik, pair)")]
    [InlineData("l.Select(f)", "RightJoin(ids, ok, ik, pair)")]
    [InlineData("none", "RightJoin(Lazy(\"j\", 3), ok, ik, pair)")]
    [InlineData("a", "RightJoin(none, ok, ik, pair)")]
    [InlineData("a", "RightJoin(Lazy(\"j\", 0), ok, ik, pair)")]
    [InlineData("a.Skip(2)", "RightJoin(ids, ok, ik, pair)")]
    [InlineData("a.Take(0)", "RightJoin(ids, ok, ik, pair)")]
    [InlineData("l.Where(p).Take(2)", "RightJoin(ids, ok, ik, pair)")]
    [InlineData("none.Where(p)", "RightJoin(ids, ok, ik, pair)")]
    [InlineData("none.Skip(1)", "RightJoin(ids, ok, ik, pair)")]
    public void EveryWalkedTerminalOverTheJoinAnswersAsSystemLinqDoes(string source, string link)
    {
        var chains = Terminals.Select(terminal => source + "." + link + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Join");
    }

    [Fact]
    public void TheJoinsFailWhereSystemLinqFailsAndWithItsParameter()
    {
        string[] chains =
        [
            "((int[])null!).Join(ids, ok, ik, pair).Count()",
            "a.Join((int[])null!, ok, ik, pair).Count()",
            "a.Join(ids, (Func<int, int>)null!, ik, pair).Count()",
            "a.LeftJoin(ids, ok, (Func<int, int>)null!, pair).Count()",
            "a.GroupJoin(ids, ok, ik, (Func<int, IEnumerable<int>, int>)null!).Count()",
            "a.Join(ids, x => boom(x) ? x : 0, ik, pair).Count()",
            "a.Join(ids, ok, x => boom(x) ? x : 0, pair).Count()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Join");
    }

    [Fact]
    public void AnEmptyInnerArrayStillHashesEveryOuterKey()
    {
        string[] chains =
        [
            "a.LeftJoin(none, ok, ik, pair, new Throwing()).ToList()",
            "a.GroupJoin(fresh, ok, ik, group, new Throwing()).Count()",
            "a.LeftJoin(none, x => new Hashed(x), x => new Hashed(x), pair).ToArray()",
            "a.GroupJoin(none, x => new Hashed(x), x => new Hashed(x), group).ToArray()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types + Keys, "Join");
    }

    [Theory]
    [InlineData("names", "Join(others, ok, ik, pair)")]
    [InlineData("named", "Join(Lazy(\"j\"), ok, ik, pair, loose)")]
    [InlineData("names.Where(w)", "LeftJoin(otherList, ok, ik, pair)")]
    [InlineData("named.Select(s)", "LeftJoin(others, ok, ik, pair, loose)")]
    [InlineData("names", "LeftJoin(silent, ok, ik, pair, loose)")]
    [InlineData("names", "GroupJoin(others, ok, ik, group)")]
    [InlineData("named", "GroupJoin(Lazy(\"j\"), ok, ik, group, loose)")]
    [InlineData("names", "RightJoin(others, ok, ik, pair)")]
    [InlineData("named", "RightJoin(Lazy(\"j\"), ok, ik, pair, loose)")]
    [InlineData("names.Where(w).Select(s)", "RightJoin(otherList, ok, ik, pair)")]
    [InlineData("silent", "RightJoin(others, ok, ik, pair, loose)")]
    [InlineData("names", "RightJoin(silent, ok, ik, pair)")]
    [InlineData("names.Take(0)", "RightJoin(Lazy(\"j\"), ok, ik, pair)")]
    public void TheJoinsOverKeysThatMayBeNullAnswerAsSystemLinqDoes(string source, string link)
    {
        var chains = TextTerminals.Select(terminal => source + "." + link + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Texts) + Comparing, "Join");
    }

    [Fact]
    public void NullableTupleAndReferenceKeysJoinAsSystemLinqDoes()
    {
        string[] chains =
        [
            "a.Join(ids, x => x % 2 == 0 ? (int?)null : x, y => y % 3 == 0 ? (int?)null : y, pair).ToList()",
            "a.LeftJoin(ids, x => x % 2 == 0 ? (int?)null : x, y => y % 3 == 0 ? (int?)null : y, pair).ToList()",
            "a.RightJoin(ids, x => x % 2 == 0 ? (int?)null : x, y => y % 3 == 0 ? (int?)null : y, pair).ToList()",
            "a.GroupJoin(ids, x => x % 2 == 0 ? (int?)null : x, y => y % 3 == 0 ? (int?)null : y, group).ToList()",
            "a.Join(ids, x => (x % 2, x % 3), y => (y % 2, y % 3), pair).ToArray()",
            "a.Join(ids, x => new Named(x), y => new Named(y), pair).ToList()",
            "a.RightJoin(ids, x => new Named(x), y => new Named(y), pair).ToList()",
            "names.Join(others, x => x?.Length, y => y?.Length, (x, y) => x + y).ToList()",
            "names.RightJoin(others, x => new Named(x?.Length ?? 0), y => new Named(y?.Length ?? 0), (x, y) => x + y)"
            + ".ToList()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals + Keyed) + Types + Referenced, "Join");
    }

    [Fact]
    public void AFailingLambdaOrANullArgumentFailsTheRightJoinAsSystemLinqDoes()
    {
        string[] chains =
        [
            "((int[])null!).RightJoin(ids, ok, ik, pair).Count()",
            "a.RightJoin((int[])null!, ok, ik, pair).Count()",
            "a.RightJoin(ids, (Func<int, int>)null!, ik, pair).Count()",
            "a.RightJoin(ids, ok, (Func<int, int>)null!, pair).Count()",
            "a.RightJoin(ids, ok, ik, (Func<int, int, int>)null!).Count()",
            "a.RightJoin(Lazy(\"j\", 4), x => boom(x) ? x : 0, ik, pair).Count()",
            "a.RightJoin(Lazy(\"j\", 4), ok, x => boom(x) ? x : 0, pair).Count()",
            "a.RightJoin(Lazy(\"j\", 4), ok, ik, (x, y) => boom(y) ? x : 0).ToList()",
            "a.Where(x => boom(x)).RightJoin(Lazy(\"j\", 4), ok, ik, pair).ToArray()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Join");
    }

    [Theory]
    [InlineData("a.Distinct().RightJoin(ids, ok, ik, pair).Count()")]
    [InlineData("a.RightJoin(ids, ok, ik, pair).Skip(1).ToList()")]
    [InlineData("a.RightJoin(ids, ok, ik, pair).Concat(ids).ToList()")]
    [InlineData("a.RightJoin(ids, ok, ik, pair).Distinct().ToList()")]
    [InlineData("a.RightJoin(ids, ok, ik, pair).RightJoin(many, ok, ik, pair).ToList()")]
    public void WhatARightJoinDoesNotRebuildStaysSystemLinqs(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain], Locals) + Types;

        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(2000)]
    public void ARepeatedJoinOverStringKeysAllocatesLessThanSystemLinqs(int size)
    {
        var source = Measured.Replace("SIZE", size.ToString(), StringComparison.Ordinal);

        var classic = Bytes(Harness.Classic(source));
        var generated = Bytes(Harness.Run(source));

        Assert.Equal(classic.Select(row => row.Name), generated.Select(row => row.Name));
        foreach (var (ours, theirs) in generated.Zip(classic))
        {
            output.WriteLine(size + " " + ours.Name + " System.Linq " + theirs.Bytes + " generated " + ours.Bytes);
        }

        // A first call also pays for the runtime's statics of the site's slot, which land on whichever site is next.
        Assert.All(
            generated.Zip(classic).Where(pair => !pair.First.Name.EndsWith("first", StringComparison.Ordinal)),
            pair => Assert.True(
                pair.First.Bytes < pair.Second.Bytes,
                pair.First.Name + ": " + pair.First.Bytes + " against " + pair.Second.Bytes));
    }

    private static List<(string Name, long Bytes)> Bytes(HarnessResult run)
    {
        Assert.Empty(run.Diagnostics);
        return
        [
            .. run.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Trim().Split('='))
                .Select(parts => (parts[0], long.Parse(parts[1], CultureInfo.InvariantCulture))),
        ];
    }
}
