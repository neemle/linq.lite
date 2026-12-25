using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OrderComparerTests
{
    // The logging comparer shows every call with its arguments; the throwing one fails at its ninth.
    private const string Locals = """
        IComparer<int> logged = new Logged<int>(), usual = Comparer<int>.Default;
        IComparer<int>? absent = null;
        _ = absent;
        var thrown = new Thrown();
        Func<int, int> k = x => { Console.Write("k" + x + " "); return x % 3; };
        Func<int, Weight> w = x => new Weight(x * 7 % 11);
        string[] words = { "b", "a", "C", "c", "B", "", "a" };

        """;

    private const string Types = """

        sealed class Logged<T> : IComparer<T>
        {
            public int Compare(T? x, T? y)
            {
                Console.Write("c" + x + "," + y + " ");
                return Comparer<T>.Default.Compare(y, x);
            }
        }

        sealed class Thrown : IComparer<int>
        {
            private int calls;

            public int Compare(int x, int y) =>
                ++calls % 9 == 0 ? throw new InvalidOperationException("ninth") : x.CompareTo(y);
        }

        readonly struct Weight(int value) : IComparable<Weight>
        {
            public int CompareTo(Weight other)
            {
                Console.Write("v" + value + "," + other.Value + " ");
                return (value / 2).CompareTo(other.Value / 2);
            }

            public int Value => value;
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".Last()", ".ElementAt(0)", ".ElementAt(2)", ".ToList()", ".ToArray()",
        ".Skip(1).First()", ".Skip(1).Take(3).ToArray()", ".Take(4).Last()",
    ];

    [Theory]
    [InlineData("a.Order(logged)")]
    [InlineData("l.OrderDescending(logged)")]
    [InlineData("a.Order(usual)")]
    [InlineData("a.OrderDescending(absent)")]
    [InlineData("a.Where(p).Order(logged)")]
    [InlineData("l.Select(f).Order(absent)")]
    [InlineData("a.Order(thrown)")]
    [InlineData("a.OrderBy(k, logged)")]
    [InlineData("l.OrderByDescending(k, usual)")]
    [InlineData("a.OrderByDescending(k, absent)")]
    [InlineData("a.Where(p).OrderBy(k, thrown)")]
    [InlineData("a.OrderBy(w, Comparer<Weight>.Default)")]
    [InlineData("a.OrderByDescending(w, Comparer<Weight>.Default)")]
    [InlineData("a.OrderByDescending(w, new Logged<Weight>())")]
    [InlineData("a.OrderBy(k).ThenBy(x => x, logged)")]
    [InlineData("a.OrderBy(k, logged).ThenByDescending(w)")]
    public void EveryTerminalCallsTheComparerAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Order");
    }

    [Theory]
    [InlineData("words.Order(StringComparer.Ordinal)")]
    [InlineData("words.OrderDescending(StringComparer.OrdinalIgnoreCase)")]
    [InlineData("words.Order(Comparer<string>.Default)")]
    [InlineData("words.Order(new Logged<string>())")]
    [InlineData("words.OrderBy(x => x, StringComparer.Ordinal)")]
    [InlineData("words.OrderByDescending(x => x, (IComparer<string>?)null)")]
    [InlineData("words.OrderBy(x => x.Length).ThenBy(x => x, StringComparer.OrdinalIgnoreCase)")]
    public void TextUnderAComparerAnswersAsSystemLinqDoes(string source)
    {
        var chains = new[]
        {
            ".First()", ".Last()", ".ElementAt(3)", ".ToList()", ".ToArray()", ".Take(3).ToList()",
            ".Contains(\"a\")", ".Where(x => x.Length > 0).ToArray()",
        }.Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Order");
    }
}
