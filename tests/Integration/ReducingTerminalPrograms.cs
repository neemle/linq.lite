using Xunit;

namespace LinqLite.Integration.Tests;

// One program per reducing terminal: its overloads behind links, over values that show the reference's order of work.
internal static class ReducingTerminalPrograms
{
    // Each chain reads "v", a sequence of the element type, and traces every lambda of its links.
    private static readonly string[] Chains =
    [
        "v.Where(x => T.Keep())",
        "v.Select(x => T.Map(x))",
        "v.Where(x => T.Keep()).Select(x => T.Map(x))",
        "v.Select(x => T.Map(x)).Where(x => T.Keep())",
        "v.Skip(1)",
        "v.Skip(1).Take(2).Select(x => T.Map(x))",
        "v.Append(head).Where(x => T.Keep())",
        "v.Prepend(head)",
        "v.Concat(v).Select(x => T.Map(x))",
        "v.Where((x, i) => i != 1)",
        "v.Select((x, i) => x)",
        "v.Select(x => T.Map(x)).Skip(1)",
        "v.Take(1..)",
    ];

    private static readonly Dictionary<string, (string Elements, string[] Terminals)> Families = new()
    {
        ["LongCount"] = ("new[] { 3, 1, 2 }", ["LongCount()", "LongCount(x => x > 1)"]),
        ["SumLong"] = (
            "new long[] { 3, long.MaxValue, 2 }",
            ["Sum()", "Sum(x => (long?)x)", "Sum(x => (int)(x % 9))", "Sum(x => (int?)(x % 9))"]),
        ["SumFloating"] = (
            "new[] { 0.1, 1e300, -0.0, double.NaN, 3.5 }",
            ["Sum()", "Sum(x => (float)x)", "Sum(x => (decimal)1)", "Sum(x => (double?)x)", "Sum(x => (float?)x)"]),
        ["SumNullable"] = ("new decimal?[] { 1.50m, null, 2.5m, decimal.MaxValue }", ["Sum()"]),
        ["AverageInt"] = (
            "new[] { 3, int.MaxValue, 2 }",
            ["Average()", "Average(x => x)", "Average(x => x > 2 ? x : (int?)null)", "Average(x => (long)x)"]),
        ["AverageZero"] = (
            "new[] { -0.0, -0.0 }",
            ["Average()", "Average(x => (float)x)", "Average(x => (double?)x)", "Average(x => -0.0m)"]),
        ["AverageNullable"] = ("new float?[] { null, 1.5f, null, 2f }", ["Average()", "Average(x => (long?)x)"]),
        ["MinMaxLong"] = (
            "new long?[] { null, -3, null, 5, -3 }",
            ["Min()", "Max()", "Min(x => x)", "Max(x => (int?)x)", "Min(x => x ?? 0)", "Max(x => x ?? -9)"]),
        ["MinMaxEnds"] = (
            "new long[] { long.MaxValue, long.MinValue, long.MaxValue, long.MinValue }",
            ["Min()", "Max()", "Min(x => (int)x)", "Max(x => (int?)x)", "Min(x => (long?)x)"]),
        ["MinMaxNaN"] = (
            "new[] { double.NaN, 2.0, double.NaN, -0.0, 0.0, 7.0 }",
            ["Min()", "Max()", "Min(x => (float)x)", "Max(x => (float)x)"]),
        ["MinMaxNullableNaN"] = (
            "new float?[] { null, float.NaN, null, 2f, float.NaN, -1f }",
            ["Min()", "Max()", "Min(x => (double?)x)", "Max(x => (double?)x)"]),
        ["MinMaxDecimal"] = (
            "new[] { 2.0m, 1.0m, 1.00m, 2.00m }",
            ["Min()", "Max()", "Min(x => x)", "Max(x => (decimal?)x)"]),
        ["MinMaxReference"] = (
            "new string?[] { null, \"b\", \"a\", null, \"c\" }",
            [
                "Min()", "Max()", "Min(StringComparer.Ordinal)", "Max(T.Order<string?>())",
                "Min(x => x)", "Max(x => x?.Length)",
            ]),
        ["MinMaxValue"] = (
            "new[] { new P(2, 1), new P(1, 2), new P(2, 3) }",
            ["Min()", "Max()", "Min(T.Order<P>())", "Max(x => x)", "Min(x => x.Key.ToString())"]),
        ["MinByMaxBy"] = (
            "new[] { new P(2, 1), new P(1, 2), new P(2, 3), new P(1, 4) }",
            [
                "MinBy(x => T.Key(x.Key))", "MaxBy(x => T.Key(x.Key))", "MinBy(x => x.Key > 1 ? \"k\" : null)",
                "MaxBy(x => x.Key, T.Order<int>())", "MinBy(x => (string?)null)",
            ]),
        ["ContainsComparer"] = (
            "new[] { \"b\", \"A\", \"c\" }",
            [
                "Contains(\"a\", StringComparer.OrdinalIgnoreCase)", "Contains(\"a\", null)",
                "Contains(\"c\", T.Equal<string>())",
            ]),
    };

    public static TheoryData<string> Names => [.. Families.Keys];

    public static string Source(string family)
    {
        var (elements, terminals) = Families[family];
        var sources = new[]
        {
            "all", "all.Take(1).ToArray()", "all.Take(0).ToArray()", "T.Listed(all)",
        };
        var blocks = sources.Select(source => "{ var v = " + source + "; var head = T.Head(v);\n" + string.Join(
            "\n",
            from chain in Chains
            from terminal in terminals
            select "T.Run(() => " + chain + "." + terminal + ");") + "\n}");
        return "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nvar all = " + elements
            + ";\n" + string.Join("\n", blocks) + "\n\n" + Support;
    }

    private const string Support = """
        public readonly record struct P(int Key, int Value) : IComparable<P>
        {
            public int CompareTo(P other) { Console.WriteLine("c" + Value + other.Value); return Key - other.Key; }
        }

        static class T
        {
            private static int s_calls;

            public static bool Keep() { s_calls++; Console.WriteLine("p" + s_calls); return s_calls % 5 != 0; }

            public static TItem Map<TItem>(TItem item) { Console.WriteLine("f" + item); return item; }

            public static List<TItem> Listed<TItem>(TItem[] items) => new(items);

            public static TItem Head<TItem>(IList<TItem> items) => items.Count > 0 ? items[0] : default!;

            public static int Key(int key) { Console.WriteLine("k" + key); return key; }

            public static IComparer<TItem> Order<TItem>() => Comparer<TItem>.Create((a, b) =>
            {
                Console.WriteLine("o" + a + "," + b);
                return Comparer<TItem>.Default.Compare(a, b);
            });

            public static IEqualityComparer<TItem> Equal<TItem>() => new Traced<TItem>();

            public static void Run<TResult>(Func<TResult> answer)
            {
                s_calls = 0;
                try
                {
                    var result = answer();
                    var bits = result switch
                    {
                        double d => "d" + BitConverter.DoubleToInt64Bits(d),
                        float f => "f" + BitConverter.SingleToInt32Bits(f),
                        null => "null",
                        _ => result.ToString(),
                    };
                    Console.WriteLine("= " + bits);
                }
                catch (Exception error)
                {
                    Console.WriteLine("! " + error.GetType().Name + " " + (error as ArgumentException)?.ParamName);
                }
            }
        }

        sealed class Traced<TItem> : IEqualityComparer<TItem>
        {
            public bool Equals(TItem? x, TItem? y)
            {
                Console.WriteLine("e" + x + "," + y);
                return EqualityComparer<TItem>.Default.Equals(x, y);
            }

            public int GetHashCode(TItem item) => 0;
        }
        """;
}
