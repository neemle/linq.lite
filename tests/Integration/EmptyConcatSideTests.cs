using Xunit;

namespace LinqLite.Integration.Tests;

// Concat with one side empty hands on the other side: a terminal walks it in place, by a span where System.Linq does,
// so a lambda that changes the list is not noticed there, and is noticed behind a later link (LINQ-353).
public sealed class EmptyConcatSideTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        foreach (var emptied in new[] { true, false })
        {
            var none = emptied ? new int[0] : new[] { 7, 8 };
            var words = emptied ? new string[0] : new[] { "x", "y" };
            foreach (var grows in new[] { false, true })
            {
        ROWS
            }
        }

        static void Row(Func<object?> go)
        {
            T.Calls = "";
            try { Console.Write(go()); }
            catch (Exception e) { Console.Write(e.GetType().Name + (e as ArgumentException)?.ParamName); }
            Console.WriteLine(" " + T.Calls);
        }

        sealed class Sorted : IComparer<int>
        {
            private readonly List<int>? _grown;
            public Sorted(List<int>? grown) { _grown = grown; }
            public int Compare(int a, int b) { T.P(a, _grown); return a.CompareTo(b); }
        }

        sealed class Same : IEqualityComparer<int>
        {
            private readonly List<int>? _grown;
            public Same(List<int>? grown) { _grown = grown; }
            public bool Equals(int a, int b) => T.P(a, _grown) && a == b;
            public int GetHashCode(int a) => a;
        }

        static class T
        {
            public static string Calls = "";
            public static int Kept<TItem>(TItem[] a, List<TItem> l) => a.Concat(l).Count(x => x is not null);
            public static List<int> Of(params int[] items) => new List<int>(items);
            public static bool P(int x, List<int>? l) { Calls += "p" + x; l?.Add(x); return x < 9; }
            public static int F(int s, int x, List<int>? l) { Calls += "f" + x; l?.Add(x); return s * 3 + x; }
        }
        """;

    private static readonly string[] Terminals =
    [
        ".Aggregate((s, x) => T.F(s, x, k))", ".Aggregate(2, (s, x) => T.F(s, x, k))",
        ".Aggregate(2, (s, x) => T.F(s, x, k), s => \"r\" + s)", ".Count(x => T.P(x, k))",
        ".Any(x => !T.P(x, k))", ".All(x => T.P(x, k))", ".Count((Func<int, bool>)null!)",
        ".Aggregate((Func<int, int, int>)null!)", ".LongCount(x => T.P(x, k))", ".Sum(x => T.F(1, x, k))",
        ".Average(x => T.F(1, x, k))", ".Min(x => T.F(1, x, k))", ".Max(x => (double)T.F(1, x, k))",
        ".Min(x => \"m\" + T.F(1, x, k))", ".MinBy(x => T.F(1, x, k))", ".MaxBy(x => x, new Sorted(k))",
        ".Min(new Sorted(k))", ".Max(new Sorted(k))", ".Max(Comparer<int>.Default)", ".Min((IComparer<int>)null!)",
        ".Contains(3, new Same(k))", ".Contains(3, null)", ".Max((Func<int, long>)null!)",
    ];

    [Theory]
    [InlineData("a.Concat(none)")]
    [InlineData("none.Concat(a)")]
    [InlineData("none.Concat(l)")]
    [InlineData("l.Concat(none)")]
    [InlineData("none.Concat((List<int>)new Kept(l))")]
    [InlineData("none.Concat(l).Select(x => x + 1)")]
    [InlineData("none.Concat(l).Where(x => T.P(x, null)).Append(5)")]
    [InlineData("none.Concat(l).Prepend(4)")]
    [InlineData("l.Concat(none).Append(5)")]
    [InlineData("l.Concat(none).Where((x, i) => i < 3)")]
    [InlineData("a.Concat(none).Append(5).Prepend(6)")]
    [InlineData("none.Concat(none).Append(5)")]
    [InlineData("none.Select(x => x + 1).Concat(l).Where(x => T.P(x, null))")]
    [InlineData("none.Where(x => T.P(x, null)).Concat(a).Select(x => x * 2)")]
    [InlineData("none.Where(x => T.P(x, null)).Concat(none).Append(1)")]
    [InlineData("none.Where(x => T.P(x, null)).Concat(l)")]
    [InlineData("none.Concat(none).Concat(l).Select(x => x + 1)")]
    [InlineData("none.Select(x => x + 1).Concat((List<int>)null!).Where(x => x > 0)")]
    [InlineData("none.Concat((List<int>)null!).Append(1)")]
    [InlineData("((int[])null!).Concat(none)")]
    [InlineData("none.Concat(a).Where(x => x > 0).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Concat(l).Select(x => x + 1).Concat((List<int>)new Kept(l)).Append(3)")]
    [InlineData("none.Where(x => T.P(x, null)).Concat(a).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Select(x => T.F(1, x, null)).Concat(a).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Where((x, i) => i < 3).Select((x, i) => x + i).Concat(a).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Where(x => T.P(x, null)).Select(x => x + 1).Concat(l).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Select(x => \"\" + x).Select(x => x.Length).Concat(a).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Where(x => x > 0).Concat(none).Concat(a).Where(x => x > 1).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Where(x => T.P(x, null)).Concat(a).Select(x => x + 1).Concat((List<int>)new Kept(l)).Concat(a)")]
    [InlineData("none.Concat(a).Where(x => T.P(x, null)).Concat(none).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Where(x => T.P(x, null)).Append(2).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Where(x => x > 0).Select(x => x + 1).Where(x => x > 1).Concat(a).Concat((List<int>)new Kept(l))")]
    [InlineData("a.Concat(none).Concat(new[] { 4 }).Where(x => T.P(x, null))")]
    [InlineData("none.Concat(l).Concat(new List<int> { 4 }).Prepend(6)")]
    [InlineData("none.Concat(a).Where(x => x > 0).Select(x => x + 1).Where(x => x > 1).Select(x => x - 1).Append(3)")]
    [InlineData("none.Where(x => x > 0).Select(x => x + 1).Where(x => x > 1).Select(x => x - 1).Concat(l).Append(3)")]
    public void ATerminalOverTheSideThatIsLeftAnswersAsSystemLinqDoes(string chain) =>
        Parity.Intercepted(Program(chain));

    [Theory]
    [InlineData("none.Concat(l)")]
    [InlineData("l.Concat(none).Append(5)")]
    [InlineData("none.Concat(l).Where((x, i) => i < 3)")]
    [InlineData("none.Select(x => x + 1).Concat(a).Where(x => T.P(x, null))")]
    [InlineData("a.Concat(none).Concat(new[] { 4 }).Select(x => x * 2)")]
    [InlineData("none.Where(x => T.P(x, null)).Concat(a).Concat((List<int>)new Kept(l))")]
    [InlineData("none.Select(x => T.F(1, x, null)).Concat(l).Select(x => x + 1).Concat((List<int>)new Kept(l))")]
    public void ItAnswersAsTheSizeOptimisedSystemLinqDoes(string chain) => SizeOptHost.AssertSame(
        Program(chain).Replace(
            "foreach (var emptied",
            "Console.WriteLine(AppContext.TryGetSwitch(\"System.Linq.Enumerable.IsSizeOptimized\", out var o) && o);\n"
            + "foreach (var emptied",
            StringComparison.Ordinal));

    [Fact]
    public void ReferenceElementsAndArraysOfADerivedTypeAreWalkedToo() => Parity.Intercepted(
        Source.Replace(
            "ROWS",
            """
                    object[] held = new string[] { "a", "b" };
                    var texts = new List<string> { "a", "b" };
                    var absent = new object[0];
                    Row(() => absent.Concat(held).Aggregate((s, x) => s + "," + x));
                    Row(() => held.Concat(absent).Count(x => x.Equals("a")));
                    Row(() => words.Concat(texts).Aggregate((s, x) => { if (grows) texts.Add(x); return s + x; }));
                    Row(() => texts.Concat(words).All(x => { if (grows) texts.Add(x); return x.Length == 1; }));
                    Row(() => none.Select(x => "" + x).Concat(texts).Where(x => x != "b").Aggregate((s, x) => s + x));
                    Row(() => none.Select(x => "" + x).Append("w").Concat(words).Count(x => x != "b"));
                    Row(() => T.Kept(words, texts));
                    Row(() => words.Concat(texts).Max());
                    Row(() => words.Concat(texts).Append("z").Any(x => { if (grows) texts.Add(x); return x == "q"; }));
            """,
            StringComparison.Ordinal));

    [Fact]
    public void AnExtremeThatGrowsTheListItWalksAnswersAsSystemLinqDoes() => Parity.Intercepted(
        Source.Replace(
            "ROWS",
            """
                    var bare = emptied ? new Item[0] : new[] { new Item(0, null), new Item(9, null) };
                    Row(() => bare.Concat(Item.Of(grows)).Min());
                    Row(() => bare.Concat(Item.Of(grows)).Max());
                    Row(() => Item.Of(grows).Concat(bare).Min(Comparer<Item>.Default));
                    Row(() => bare.Concat(Item.Of(grows)).Max((IComparer<Item>)null!));
                    Row(() => bare.Concat(Item.Of(grows)).Min(new Reversed()));
                    Row(() => bare.Concat(Item.Of(grows)).Max(new Reversed()));
            """,
            StringComparison.Ordinal)
        + """

        sealed class Item : IComparable<Item>
        {
            private readonly int _value;
            private readonly List<Item>? _grown;
            public Item(int value, List<Item>? grown) { _value = value; _grown = grown; }
            public static List<Item> Of(bool grows)
            {
                var items = new List<Item>();
                foreach (var value in new[] { 2, 1, 3 }) items.Add(new Item(value, grows ? items : null));
                return items;
            }

            public int CompareTo(Item? other)
            {
                T.Calls += "c" + _value;
                _grown?.Add(this);
                return _value.CompareTo(other!._value);
            }

            public override string ToString() => "i" + _value;
        }

        sealed class Reversed : IComparer<Item>
        {
            public int Compare(Item? a, Item? b) => b!.CompareTo(a);
        }
        """);

    private static string Program(string chain)
    {
        var rows = Terminals.Select(terminal => """
                    {
                        var a = new[] { 1, 2, 3 };
                        var l = T.Of(1, 2, 3);
                        var k = grows ? l : null;
                        Row(() => CHAIN);
                    }
            """.Replace("CHAIN", chain + terminal, StringComparison.Ordinal));
        return Source.Replace("ROWS", string.Join("\n", rows), StringComparison.Ordinal)
            + "\nsealed class Kept : List<int> { public Kept(List<int> from) : base(from) { } }\n";
    }
}
