using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OrderByOperatorTests
{
    // Keys tie by construction, so stability shows; the logging key and the selectors print each call.
    private const string Locals = """
        Func<int, int> k = x => { Console.Write("k" + x + " "); return x % 3; };
        Func<int, string> s = x => { Console.Write("s" + x + " "); return new[] { "b", "A", "a", "B" }[x % 4]; };
        Func<int, double> d = x => x == 2 ? double.NaN : x == 3 ? -0.0 : x == 4 ? 0.0 : x % 3;
        Func<int, (int, bool)> t = x => (x % 3, x % 2 == 0);
        Func<int, Weight> w = x => { Console.Write("w" + x + " "); return new Weight(x * 7 % 11); };
        Func<int, Tag?> tag = x => x % 3 == 0 ? null : new Tag(x % 2);
        int[] many = new int[40];
        for (var at = 0; at < many.Length; at++) many[at] = at * 37 % 41;
        string[] words = { "b", "a", "C", "c", "B", "" };

        """;

    private const string Types = """

        readonly struct Weight(int value) : IComparable<Weight>
        {
            public int Value => value;
            public int CompareTo(Weight other)
            {
                Console.Write("c" + value + "," + other.Value + " ");
                return (value / 2).CompareTo(other.Value / 2);
            }
        }

        sealed class Tag(int value) : IComparable<Tag>
        {
            public int Value => value;
            public int CompareTo(Tag? other)
            {
                Console.Write("t" + value + "," + other?.Value + " ");
                return other is null ? 1 : value.CompareTo(other.Value);
            }
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".Last()", ".FirstOrDefault()", ".LastOrDefault()", ".ElementAt(0)",
        ".ElementAt(2)", ".ElementAt(-1)", ".ElementAt(99)", ".ElementAtOrDefault(20)", ".ToList()", ".ToArray()",
        ".Contains(2)", ".Count(q)", ".Any(q)", ".All(q)", ".First(q)", ".Last(q)", ".LastOrDefault(q)",
        ".Select(f).ToList()", ".Select(f).ToArray()", ".Select(f).First()", ".Select(f).Last()",
        ".Select(f).ElementAt(1)", ".Select(f).Count()", ".Select(f).Any()", ".Where(p).ToList()",
        ".Where(p).ToArray()", ".Where(p).First()", ".Where(p).Last()", ".Where(p).ElementAt(1)",
        ".Where(p).Count()", ".Where(p).Select(f).ToList()", ".Select(f).Where(p).ToArray()",
    ];

    [Theory]
    [InlineData("a.OrderBy(k)")]
    [InlineData("l.OrderByDescending(k)")]
    [InlineData("none.OrderBy(k)")]
    [InlineData("new[] { 5 }.OrderByDescending(k)")]
    [InlineData("a.Where(p).OrderBy(k)")]
    [InlineData("l.Select(f).OrderByDescending(k)")]
    [InlineData("many.OrderBy(k)")]
    [InlineData("many.OrderByDescending(x => x)")]
    [InlineData("many.OrderBy(x => x)")]
    [InlineData("a.OrderBy(s)")]
    [InlineData("many.OrderByDescending(s)")]
    [InlineData("a.OrderBy(d)")]
    [InlineData("many.OrderByDescending(d)")]
    [InlineData("many.OrderBy(t)")]
    [InlineData("many.OrderBy(w)")]
    [InlineData("many.OrderByDescending(w)")]
    [InlineData("a.OrderBy(tag)")]
    [InlineData("many.OrderByDescending(tag)")]
    public void EveryTerminalCallsAndAnswersAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "OrderBy");
    }

    [Fact]
    public void TheFailuresAndASnapshotAreSystemLinqs()
    {
        string[] chains =
        [
            "((int[])null!).OrderBy(k).Count()",
            "((List<int>)null!).OrderByDescending((Func<int, int>)null!).ToList()",
            "a.OrderBy((Func<int, int>)null!).First()",
            "a.Where(p).OrderByDescending((Func<int, int>)null!).ToArray()",
            "a.OrderBy(x => x == 3 ? throw new InvalidOperationException() : x).ToList()",
            "a.OrderBy(x => x == 3 ? throw new InvalidOperationException() : x).Last()",
            "words.OrderBy(x => x).ToList()",
            "words.OrderByDescending(x => x).Select(x => x + \"!\").ToArray()",
            "words.OrderBy(x => x.Length).Last()",
            "l.OrderBy(x => { l[0] = 100; return x; }).ToList()",
            "a.OrderByDescending(x => { a[0] = 100; return x; }).ElementAt(1)",
            "a.OrderBy(x => new Weight(x)).Select(x => { a[1] = 50; return x; }).ToArray()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "OrderBy");
    }

    [Theory]
    [InlineData("a.OrderBy(k)")]
    [InlineData("l.OrderByDescending(k)")]
    [InlineData("a.Order()")]
    [InlineData("a.OrderBy(k).ThenBy(x => x)")]
    [InlineData("a.OrderBy(k).Skip(1)")]
    [InlineData("a.Order().Take(6)")]
    public void TheSelectorsBehindTheLastFilterRunOnTheAnsweredElementOnly(string source)
    {
        string[] links =
        [
            ".Where(p).Select(f).Last()", ".Where(p).Select(f).LastOrDefault()", ".Where(p).Select(f).ElementAt(1)",
            ".Where(p).Select(f).ElementAtOrDefault(99)", ".Where(p).Select(f).Select(f).Last()",
            ".Where(p).Select(f).Where(q).Select(f).ElementAt(0)",
            ".Where(x => x > 0).Select(x => 10 / (x - 1)).Last()",
            ".Where(x => x > 0).Select(x => 10 / (x - 1)).ElementAt(2)", ".Where(x => x > 9).Select(f).Last()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(links.Select(link => source + link), Locals) + Types, "Order");
    }

    [Fact]
    public void ACountOverASelectorThatGrowsItsListIsReadBeforeTheWalk()
    {
        const string Grown = """
            List<int> one = new() { 3, 1, 2 };
            List<int> two = new() { 3, 1, 2 };

            """;
        string[] chains =
        [
            "one.Select(x => { one.Add(x); return x; }).OrderBy(x => x).Count()",
            "two.Select(x => { two.Add(x); return x; }).OrderBy(x => x).Skip(1).Count()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals + Grown) + Types, "Order");
    }

    [Theory]
    [InlineData("a.OrderByDescending(x => x).OrderBy(x => x).First()")]
    [InlineData("a.OrderBy(x => x).Sum()")]
    [InlineData("new[] { \"a\" }.OrderBy<object, int>(x => 1).First()")]
    public void AnOrderingByAKeyOutsideTheTableStaysOnSystemLinq(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain]);

        var chains = ReportReader.Chains(Harness.Report(source).Report)
            .Where(entry => entry.Chain.Contains("OrderBy", StringComparison.Ordinal));

        Assert.DoesNotContain(chains, entry => entry.Outcome == "Intercepted");
        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }
}
