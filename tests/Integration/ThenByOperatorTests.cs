using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ThenByOperatorTests
{
    // Every selector and comparison prints, so which level is asked, when and for which element all show.
    private const string Locals = """
        Func<int, int> k = x => { Console.Write("k" + x + " "); return x % 3; };
        Func<int, int> m = x => { Console.Write("m" + x + " "); return x % 2; };
        Func<int, string> s = x => { Console.Write("s" + x + " "); return new[] { "b", "A", "a", "B" }[x % 4]; };
        Func<int, Weight> w = x => { Console.Write("w" + x + " "); return new Weight(x * 7 % 11); };
        int[] many = new int[40];
        for (var at = 0; at < many.Length; at++) many[at] = at * 37 % 41;
        string[] words = { "b", "a", "C", "c", "B", "" };

        """;

    private const string Types = """

        readonly struct Weight(int value) : IComparable<Weight>
        {
            public int CompareTo(Weight other)
            {
                Console.Write("c" + value + "," + other.Value + " ");
                return (value / 3).CompareTo(other.Value / 3);
            }

            public int Value => value;
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".Last()", ".FirstOrDefault()", ".LastOrDefault()", ".ElementAt(0)",
        ".ElementAt(2)", ".ElementAt(-1)", ".ElementAt(99)", ".ToList()", ".ToArray()", ".Contains(2)",
        ".Count(q)", ".First(q)", ".Last(q)", ".Select(f).ToList()", ".Select(f).First()", ".Select(f).Count()",
        ".Where(p).ToArray()", ".Where(p).Last()", ".Where(p).Select(f).ToList()",
    ];

    [Theory]
    [InlineData("a.OrderBy(k).ThenBy(m)")]
    [InlineData("l.OrderBy(k).ThenByDescending(m)")]
    [InlineData("none.OrderByDescending(k).ThenBy(m)")]
    [InlineData("a.Order().ThenByDescending(m)")]
    [InlineData("a.OrderDescending().ThenBy(k)")]
    [InlineData("a.Where(p).OrderByDescending(m).ThenByDescending(k)")]
    [InlineData("l.Select(f).OrderBy(m).ThenBy(k).ThenBy(x => x)")]
    [InlineData("many.OrderBy(m).ThenBy(k).ThenByDescending(x => x)")]
    [InlineData("many.OrderByDescending(k).ThenBy(w).ThenByDescending(m).ThenBy(s)")]
    [InlineData("many.OrderBy(s).ThenByDescending(w)")]
    [InlineData("many.OrderBy(w).ThenBy(s)")]
    public void EveryTerminalCallsAndAnswersAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "ThenBy");
    }

    [Theory]
    [InlineData("words.Order().ThenBy(x => x.Length)")]
    [InlineData("words.OrderBy(x => x.Length).ThenByDescending(x => x)")]
    public void FurtherKeysOfTextAnswerAsSystemLinqDoes(string source)
    {
        var chains = new[]
        {
            ".Count()", ".First()", ".Last()", ".ElementAt(2)", ".ToList()", ".ToArray()", ".Contains(\"a\")",
            ".Select(x => x + \"!\").ToList()", ".Where(x => x.Length > 0).ToArray()",
        }.Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "ThenBy");
    }

    [Fact]
    public void TheFailuresOfAFurtherKeyAreSystemLinqs()
    {
        string[] chains =
        [
            "a.OrderBy(k).ThenBy((Func<int, int>)null!).ToList()",
            "a.Order().ThenByDescending((Func<int, int>)null!).First()",
            "((int[])null!).OrderBy(k).ThenBy(m).Count()",
            "a.OrderBy(k).ThenBy(x => x == 3 ? throw new InvalidOperationException() : x).ToArray()",
            "a.OrderBy(k).ThenBy(x => x == 3 ? throw new InvalidOperationException() : x).Last()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "ThenBy");
    }

    [Theory]
    [InlineData("a.OrderBy(x => x).ThenBy(x => x, Comparer<int>.Default).First()")]
    [InlineData("a.Order().ThenBy(x => x).ThenBy(x => x).ThenBy(x => x).ThenBy(x => x).First()")]
    public void AFurtherKeyOutsideTheTableStaysOnSystemLinq(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain]);

        var chains = ReportReader.Chains(Harness.Report(source).Report)
            .Where(entry => entry.Chain.Contains("Order", StringComparison.Ordinal)).ToList();

        Assert.DoesNotContain(chains, entry => entry.Outcome == "Intercepted");
        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }
}
