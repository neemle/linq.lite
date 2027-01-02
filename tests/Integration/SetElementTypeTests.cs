using Xunit;

namespace LinqLite.Integration.Tests;

// The set operators over elements, keys and comparers whose every call shows in the output.
public sealed class SetElementTypeTests
{
    private const string Program = """
        #nullable disable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        byte[] ya = { 1, 2, 3, 2, 1, 250, 0 };
        byte[] yb = { 2, 250, 7, 7 };
        Key[] ka = { new(1), new(2), new(3), new(2), new(1) };
        Key[] none = Array.Empty<Key>();
        List<Key> kb = new() { new(2), new(7), new(7) };
        Item[] ia = { new(1), null, new(2), new(1), null, new(3) };
        Item[] ib = { new(2), null, new(7) };
        int[] a = { 1, 2, 3, 4, 5, 2, 1, 6, 3 };
        int[] b = { 2, 4, 9, 4, 7 };
        IEqualityComparer<int> eq = new Fails(0);
        IEqualityComparer<int> other = new Fails(-1);
        IEqualityComparer<int> nobody = null;

        IEnumerable<int> Read()
        {
            try
            {
                Console.Write("read4 ");
                yield return 4;
                Console.Write("read8 ");
                yield return 8;
            }
            finally
            {
                Console.Write("closed ");
            }
        }

        CHAINS

        static class S
        {
            public static string Text(object value)
            {
                if (value is not System.Collections.IEnumerable all)
                {
                    return value?.ToString() ?? "null";
                }

                var text = "";
                foreach (var item in all)
                {
                    text += (item?.ToString() ?? "null") + ",";
                }

                return text;
            }
        }

        readonly struct Key : IEquatable<Key>
        {
            public Key(int value) => Value = value;

            public int Value { get; }

            public bool Equals(Key second)
            {
                Console.Write("q" + Value + second.Value + " ");
                return Value == second.Value;
            }

            public override bool Equals(object second) => second is Key key && Equals(key);

            public override int GetHashCode()
            {
                Console.Write("g" + Value + " ");
                return Value % 3;
            }

            public override string ToString() => "K" + Value;
        }

        sealed class Item
        {
            private readonly int _value;

            public Item(int value) => _value = value;

            public override bool Equals(object second)
            {
                Console.Write("r" + _value + " ");
                return second is Item item && _value == item._value;
            }

            public override int GetHashCode()
            {
                Console.Write("i" + _value + " ");
                return _value % 3;
            }

            public override string ToString() => "I" + _value;
        }

        // Every call shows; the call numbered at throws.
        sealed class Fails(int at) : IEqualityComparer<int>
        {
            private int _calls;

            public bool Equals(int x, int y)
            {
                Tick("e" + x + y);
                return x % 7 == y % 7;
            }

            public int GetHashCode(int value)
            {
                Tick("h" + value);
                return value % 7;
            }

            private void Tick(string call)
            {
                Console.Write(call + " ");
                if (++_calls == at)
                {
                    throw new InvalidOperationException("comparer");
                }
            }
        }
        """;

    private static readonly (string First, string Second)[] Pairs =
        [("ya", "yb"), ("ka", "kb"), ("none", "kb"), ("ia", "ib")];

    private static readonly string[] Links =
    [
        "Union({0})", "Except({0})", "Intersect({0})", "DistinctBy(v => v)", "UnionBy({0}, v => v)",
        "ExceptBy({0}, v => v)", "IntersectBy({0}, v => v)",
    ];

    private static readonly string[] Compared =
    [
        "a.Distinct(EqualityComparer<int>.Default).ToArray()",
        "a.Union(b, EqualityComparer<int>.Default).ToArray()",
        "a.Except(b, EqualityComparer<int>.Default).ToArray()",
        "a.Intersect(b, EqualityComparer<int>.Default).ToArray()",
        "a.Distinct(new Fails(3)).Count()",
        "a.Where(v => v > 1).Distinct(new Fails(5)).Sum()",
        "a.Union(b, new Fails(12)).Count()",
        "a.Union(b, new Fails(12)).ToList()",
        "a.Except(b, new Fails(4)).ToArray()",
        "a.Intersect(b, new Fails(9)).First()",
        "a.DistinctBy(v => v, new Fails(3)).Count()",
        "a.UnionBy(b, v => v, new Fails(12)).ToArray()",
        "a.ExceptBy(b, v => v, new Fails(4)).Count()",
        "a.IntersectBy(b, v => v, new Fails(9)).Last()",
        "a.DistinctBy(v => v % 3, nobody).ToArray()",
        "a.UnionBy(b, v => v % 3, nobody).ToArray()",
        "a.ExceptBy(b, v => v, nobody).ToArray()",
        "a.IntersectBy(b, v => v, nobody).ToArray()",
        "a.UnionBy(Read(), v => v == 8 ? throw new InvalidOperationException(\"key\") : v).Count()",
    ];

    private static readonly string[] Left =
    [
        "ka.Union(kb).Union(ka).Count()",
        "ka.Union(kb).Where(v => v.Value > 1).ToArray()",
        "ka.Union(kb).First()",
        "a.Union(b, eq).Union(a, eq).Count()",
        "a.Union(b, eq).Union(a, other).Count()",
        "a.Union(b, eq).Union(a).Count()",
        "a.Distinct(eq).Contains(9)",
        "a.Distinct(nobody).Contains(9)",
    ];

    [Fact]
    public void EveryCallOnElementsKeysAndComparersIsSystemLinqs()
    {
        var typed = from pair in Pairs
                    from link in Links
                    from terminal in new[] { ".Count()", ".ToList()" }
                    select pair.First + "." + string.Format(link, pair.Second) + terminal;
        var taken = typed.Concat(Compared).ToList();
        var source = Program.Replace(
            "CHAINS",
            string.Join(
                "\n",
                taken.Concat(Left).Select((chain, number) =>
                    "try { Console.WriteLine(\"" + number + ":\" + S.Text(" + chain + ")); }\n"
                    + "catch (InvalidOperationException e) { Console.WriteLine(\"" + number + "!\" + e.Message); }")),
            StringComparison.Ordinal);
        var run = Harness.Report(source);

        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
        Parity.AssertTaken(run, taken.Count, Left.Length);
    }
}
