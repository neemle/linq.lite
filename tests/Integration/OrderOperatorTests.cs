using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OrderOperatorTests
{
    // Rank logs every comparison and ties its neighbours, so the comparisons, their order and stability all show.
    private const string Locals = """
        Rank[] ranks = { new(5), new(1), new(4), new(0), new(2), new(3) };
        Rank[] many = new Rank[40];
        for (var at = 0; at < many.Length; at++) many[at] = new Rank(at * 37 % 41);
        string[] words = { "b", "a", "C", "c", "B", "" };
        double[] reals = { 2, double.NaN, -0.0, 0.0, 1 };
        int?[] gaps = { 3, null, 1, null, 2 };
        DayOfWeek[] days = { DayOfWeek.Friday, DayOfWeek.Monday, DayOfWeek.Sunday };
        List<int> grown = new() { 3, 1, 2 };
        Func<int, bool> grow = x => { if (grown.Count < 9) grown.Add(x); return true; };

        """;

    private const string Types = """

        sealed class Rank(int value) : IComparable<Rank>
        {
            public int Value => value;
            public int CompareTo(Rank? other)
            {
                Console.Write("c" + value + "," + other!.Value + " ");
                return (value / 2).CompareTo(other.Value / 2);
            }
            public override string ToString() => "k" + value;
        }

        sealed class Opaque;

        """;

    // The predicate of a sorted walk calls the same site again, while its arrays are out.
    private const string Reentrant = """
        static int Deep(int[] s, int depth) =>
            s.OrderDescending().Where(x => depth > 1 || Deep(s, depth + 1) > x - 9).First();

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".ElementAt(0)",
        ".ElementAt(2)", ".ElementAt(-1)", ".ElementAt(99)", ".ElementAtOrDefault(1)", ".ToList()", ".ToArray()",
    ];

    private static readonly string[] Predicated =
    [
        ".Count(q)", ".Any(q)", ".All(q)", ".First(q)", ".FirstOrDefault(q)", ".Last(q)", ".LastOrDefault(q)",
        ".Contains(2)",
    ];

    private static readonly string[] Behind =
    [
        ".Select(f).ToList()", ".Select(f).ToArray()", ".Select(f).First()", ".Select(f).Last()",
        ".Select(f).ElementAt(1)", ".Select(f).Count()", ".Select(f).Any()", ".Select(f).Contains(6)",
        ".Select(f).Last(q)", ".Where(p).ToList()", ".Where(p).ToArray()", ".Where(p).First()", ".Where(p).Last()",
        ".Where(p).ElementAt(1)", ".Where(p).Count()", ".Where(p).Any()", ".Where(p).Contains(3)",
        ".Where(p).Select(f).ToList()", ".Select(f).Where(p).ToArray()",
    ];

    [Theory]
    [InlineData("a.Order()")]
    [InlineData("a.OrderDescending()")]
    [InlineData("l.Order()")]
    [InlineData("none.Order()")]
    [InlineData("fresh.OrderDescending()")]
    [InlineData("ln.Order()")]
    [InlineData("a.Where(p).Order()")]
    [InlineData("l.Where(p).OrderDescending()")]
    [InlineData("a.Select(f).Order()")]
    [InlineData("l.Select(f).OrderDescending()")]
    [InlineData("a.Where(p).Select(f).Order()")]
    [InlineData("l.Select(f).Where(p).Order()")]
    public void EveryTerminalOfAStableElementTypeAnswersAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Concat(Predicated).Concat(Behind).Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Order");
    }

    [Theory]
    [InlineData("ranks.Order()")]
    [InlineData("many.Order()")]
    [InlineData("many.OrderDescending()")]
    [InlineData("ranks.Where(_ => true).Order()")]
    [InlineData("words.Order()")]
    [InlineData("words.OrderDescending()")]
    [InlineData("reals.Order()")]
    [InlineData("reals.OrderDescending()")]
    [InlineData("gaps.Order()")]
    [InlineData("days.OrderDescending()")]
    public void EveryTerminalComparesInSystemLinqsOrder(string source)
    {
        var chains = Terminals.Concat(
            [
                ".Select(x => x).ToList()", ".Select(x => x).ToArray()", ".Select(x => x).Last()",
                ".Where(_ => true).ToList()", ".Where(_ => true).ElementAt(1)", ".Count(_ => true)",
                ".Last(_ => true)", ".ElementAt(20)", ".ElementAt(39)",
            ])
            .Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Order");
    }

    [Fact]
    public void TheFailuresAndAReentrantSortAreSystemLinqs()
    {
        string[] chains =
        [
            "((int[])null!).Order().Count()",
            "((List<int>)null!).OrderDescending().ToList()",
            "a.Where(boom).Order().First()",
            "a.Order().Where(boom).ToArray()",
            "a.Order().Select(x => x / (x - 3)).ToList()",
            "new[] { new Opaque(), new Opaque() }.Order().ToArray()",
            "new[] { new Opaque(), new Opaque() }.Order().First()",
            "new[] { new Opaque() }.Order().ToArray()",
            "grown.Where(grow).Order().First()",
            "grown.Where(grow).Order().ToList()",
            "a.Order().Select(x => a.OrderDescending().ElementAt(x % 3)).ToList()",
            "Deep(a, 0)",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals + Reentrant) + Types, "Order");
    }

    [Fact]
    public void ALargeSortGivesItsArraysBackAndSortsAgain()
    {
        string[] chains =
        [
            "Enumerable.Range(0, 100000).ToArray().OrderDescending().ElementAt(3)",
            "Enumerable.Range(0, 100000).ToArray().Where(x => x > 5).Order().First()",
            "a.Order().ToList()",
        ];
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains.Concat(chains)), "Order");
    }

    // What the ordered iterator of System.Linq answers beyond these stays on it, and so do the other sources.
    [Theory]
    [InlineData("a.Order().Sum()")]
    [InlineData("a.Order().Single()")]
    [InlineData("a.Order().Min()")]
    [InlineData("a.Order().Aggregate((s, x) => s + x)")]
    [InlineData("a.Order().Order().First()")]
    [InlineData("a.Order().Distinct().ToList()")]
    [InlineData("a.Order().ElementAt(^1)")]
    [InlineData("a.Skip(1).Order().First()")]
    [InlineData("new HashSet<int>(a).Order().First()")]
    [InlineData("a.Order(Comparer<int>.Default).First()")]
    public void AnOrderingOutsideTheTableStaysOnSystemLinq(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain]);

        var chains = ReportReader.Chains(Harness.Report(source).Report)
            .Where(entry => entry.Chain.Contains("Order", StringComparison.Ordinal));

        Assert.DoesNotContain(chains, entry => entry.Outcome == "Intercepted");
        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }
}
