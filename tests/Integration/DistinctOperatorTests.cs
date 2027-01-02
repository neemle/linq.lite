using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DistinctOperatorTests
{
    private const string Locals = """
        Key[] keys = { new(1), new(2), new(1), new(3), new(2) };
        Key?[] gapped = { new(1), null, new(1), new(3), null };
        Pair[] pairs = { new(1), new(2), new(1), new(3), new(2) };
        bool[] bools = { true, true, false, true };
        byte[] bytes = { 0, 3, 3, 255, 0, 7 };
        List<byte> byteList = new(bytes);
        Hue[] hues = { Hue.Blue, Hue.Red, Hue.Blue, (Hue)7, Hue.Red };
        long[] longs = { 5, -1, 5, long.MaxValue, -1 };
        string?[] words = { "b", null, "a", "b", null, "" };
        (int, string)[] tuples = { (1, "a"), (2, "b"), (1, "a"), (1, "b") };

        """;

    private const string Types = """

        sealed class Key(int value)
        {
            public int Value => value;
            public override int GetHashCode() { Console.Write("h" + value + " "); return value % 2; }
            public override bool Equals(object? other)
            {
                Console.Write("e" + value + ((Key)other!).Value + " ");
                return other is Key key && key.Value == value;
            }
            public override string ToString() => "k" + value;
        }

        readonly struct Pair(int value)
        {
            private readonly int _value = value;
            public override int GetHashCode() { Console.Write("h" + _value + " "); return _value % 2; }
            public override bool Equals(object? other)
            {
                Console.Write("e" + _value + ((Pair)other!)._value + " ");
                return other is Pair pair && pair._value == _value;
            }
            public override string ToString() => "p" + _value;
        }

        enum Hue : byte { Red, Green, Blue = 200 }

        """;

    private const string Comparer = """

        sealed class Logged : System.Collections.Generic.IEqualityComparer<int>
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

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".Single()",
        ".ToList()", ".ToArray()", ".Where(_ => true).Count()", ".Where(_ => true).First()", ".Count(_ => true)",
        ".Select(x => { Console.Write(\"s\" + x); return x; }).ToList()",
        ".Select(x => { Console.Write(\"s\" + x); return x; }).First()",
        ".Select(x => { Console.Write(\"s\" + x); return x; }).Count()",
        ".Take(2).ToList()", ".Skip(1).ToArray()",
    ];

    [Theory]
    [InlineData("a")]
    [InlineData("l")]
    [InlineData("none")]
    [InlineData("a.Where(p)")]
    [InlineData("l.Select(f)")]
    [InlineData("keys")]
    [InlineData("gapped")]
    [InlineData("pairs")]
    [InlineData("bools")]
    [InlineData("bytes")]
    [InlineData("byteList")]
    [InlineData("bytes.Where(x => x > 0)")]
    [InlineData("a.Select(x => (sbyte)(x - 3))")]
    [InlineData("hues")]
    [InlineData("longs")]
    [InlineData("words")]
    [InlineData("tuples")]
    public void EveryTerminalAnswersAndComparesAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + ".Distinct()" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Distinct");
    }

    [Theory]
    [InlineData("a.Distinct(new Logged())")]
    [InlineData("l.Where(p).Distinct(new Logged())")]
    [InlineData("none.Distinct(new Logged())")]
    [InlineData("a.Distinct((IEqualityComparer<int>?)null)")]
    public void EveryTerminalWithAComparerAnswersAndComparesAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types + Comparer, "Distinct");
    }

    // The terminals that walk the whole of what is kept, behind Skip and Take as well.
    [Theory]
    [InlineData("a")]
    [InlineData("l")]
    [InlineData("none")]
    [InlineData("a.Where(p)")]
    [InlineData("l.Select(f)")]
    [InlineData("a.Skip(1).Take(4)")]
    [InlineData("l.Skip(2).Take(9)")]
    public void EveryFoldingTerminalAnswersAsSystemLinqDoes(string source)
    {
        string[] terminals =
        [
            ".Sum()", ".Min()", ".Max()", ".Aggregate((s, x) => s * 7 + x)", ".Aggregate(1, (s, x) => s * 7 + x)",
            ".Aggregate(1, (s, x) => s * 7 + x, s => s + 1)", ".All(q)", ".All(x => x > 0)",
        ];
        var chains = terminals.Select(terminal => source + ".Distinct()" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Distinct");
    }

    [Theory]
    [InlineData("keys")]
    [InlineData("pairs")]
    [InlineData("bytes")]
    [InlineData("words")]
    public void TheElementsKeptAreFoldedInSystemLinqsOrder(string source)
    {
        string[] terminals =
        [
            ".All(x => { Console.Write(\"a\" + x + \" \"); return true; })",
            ".Aggregate((s, x) => { Console.Write(\"g\" + s + x + \" \"); return x; })",
        ];
        var chains = terminals.Select(terminal => source + ".Distinct()" + terminal);
        if (source is "bytes" or "words")
        {
            chains = chains.Append(source + ".Distinct().Min()").Append(source + ".Distinct().Max()");
        }

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Distinct");
    }

    [Fact]
    public void ElementAtBehindTheLinkIsSystemLinqs()
    {
        string[] chains =
        [
            "a.Distinct().ElementAt(0)", "a.Distinct().ElementAt(2)", "l.Where(p).Distinct().ElementAt(-1)",
            "l.Skip(1).Take(3).Distinct().ElementAtOrDefault(9)", "keys.Distinct().ElementAt(1)",
        ];

        Parity.Untouched(LaterOperatorPrograms.Wrap(chains, Locals) + Types);
    }

    // More kept elements than the builder's first segment, so that the copy out of the set is what is read.
    [Fact]
    public void TheArraysAndListsCopiedOutOfTheSetAreSystemLinqs()
    {
        string[] chains =
        [
            "many.Distinct().ToArray()",
            "many.Distinct().ToList()",
            "many.Where(p).Distinct().ToArray()",
            "many.Select(f).Distinct().ToList()",
            "many.Skip(3).Take(30).Distinct().ToArray()",
            "many.Distinct(new Logged()).ToArray()",
            "many.Union(a).ToArray()",
            "a.Where(q).Union(many).ToList()",
            "many.Union(l, new Logged()).ToList()",
            "none.Union(none).ToArray()",
            "none.Where(p).Distinct().ToArray()",
            "ln.Distinct().ToList()",
            "many.Where(boom).Distinct().ToArray()",
            "wide.Distinct().ToArray()",
            "wide.Distinct().ToList()",
            "wide.Select(x => (sbyte)x).Distinct().ToArray()",
            "wide.Distinct().Count()",
            "many.Append(3).Distinct().Count()",
            "many.Skip(3).Take(30).Distinct().Count()",
            "many.Select(f).Distinct().Count()",
            "many.Where(boom).Distinct().Count()",
            "many.Distinct().Distinct().Count()",
            "many.Distinct().Count()",
        ];
        const string locals = """
            int[] many = new int[60];
            for (var i = 0; i < many.Length; i++) many[i] = (i * 7) % 41;
            byte[] wide = new byte[600];
            for (var i = 0; i < wide.Length; i++) wide[i] = (byte)((i * 7) % 256);

            """;
        var source = LaterOperatorPrograms.Wrap(chains, Locals + locals) + Types + Comparer;

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(source, "To");
        Parity.AssertSame(Harness.Classic(source), Harness.Run(source, OptimizationLevel.Release));
    }

    // The set a Count keeps is emptied between calls: after another source, after a throw mid-walk and reentered.
    [Fact]
    public void ALaterCallAtASiteWithAKeptSetCountsItsOwnElements()
    {
        const string source = """
            using System;
            using System.Linq;

            static int Counted(int[] items, Func<int, bool> kept) => items.Where(kept).Distinct().Count();

            Func<int, bool> all = _ => true;
            Console.WriteLine(Counted([1, 2, 3], all));
            Console.WriteLine(Counted([4, 4, 5], all));
            try { Counted([6, 7, 8], x => x < 7 ? true : throw new InvalidOperationException()); }
            catch (InvalidOperationException) { Console.WriteLine("thrown"); }
            Console.WriteLine(Counted([9], all));
            Func<int, bool> reentering = x => { if (x == 2) Console.WriteLine(Counted([7, 8], all)); return true; };
            Console.WriteLine(Counted([1, 2, 3], reentering));
            Console.WriteLine(Counted([5], all));
            """;

        Parity.Intercepted(source);
    }

    [Fact]
    public void ContainsBehindAComparerIsSystemLinqs()
    {
        var source = LaterOperatorPrograms.Wrap(["a.Distinct(new Logged()).Contains(2)"], Locals) + Types + Comparer;

        Parity.Untouched(source);
        var reported = ReportReader.Chains(Harness.Report(source).Report);
        Assert.Contains(reported, chain => chain is { Chain: "Distinct.Contains", Reason: "LinkOutsideUnitTable" });
    }

    [Fact]
    public void ContainsAndTheFailuresAreSystemLinqs()
    {
        string[] chains =
        [
            "a.Distinct().Contains(2)",
            "a.Distinct().Distinct().First()",
            "keys.Distinct().Distinct().Any()",
            "keys.Distinct().Distinct().Contains(keys[3])",
            "keys.Distinct().Contains(keys[3])",
            "l.Where(p).Distinct().Contains(9)",
            "((int[])null!).Distinct().Count()",
            "((List<int>)null!).Distinct().ToList()",
            "a.Where(boom).Distinct().Count()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Distinct");
    }
}
