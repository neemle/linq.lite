using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GatheredOrderingTests
{
    private const string Shop = """
        Order[] orders = { new(1, 1, 30), new(2, 2, 5), new(3, 1, 12), new(4, 9, 7), new(5, 2, 40), new(6, 3, 42),
            new(7, 4, 1), new(8, 4, 41), new(9, 5, 3) };
        List<Order> placed = new(orders);
        Order[] nothing = Array.Empty<Order>();
        Order[] single = { new(1, 7, 3) };
        Func<Order, int> by = o => { Console.Write("k" + o.Id + " "); return o.UserId; };
        Func<IGrouping<int, Order>, int> key = g => { Console.Write("o" + g.Key + " "); return g.Key; };
        Func<IGrouping<int, Order>, int> count = g => { Console.Write("c" + g.Key + " "); return g.Count(); };
        Func<IGrouping<int, Order>, bool> many = g => { Console.Write("m" + g.Key + " "); return g.Count() > 1; };
        Func<IGrouping<int, Order>, int> sum = g => { Console.Write("s" + g.Key + " "); return g.Sum(o => o.Total); };
        Func<Order, int> broken = o => o.Id == 3 ? throw new InvalidOperationException("key") : o.UserId;
        _ = (Func<object[]>)(() => new object[] { orders, placed, nothing, single, by, key, count, many, sum,
            broken });

        """;

    private const string Records = """

        sealed record Order(int Id, int UserId, int Total);

        """;

    private const string Repeated = """

        static class Store
        {
            public static string Top(Order[] orders) => S.Text(orders.GroupBy(o => o.UserId)
                .Select(g => new { g.Key, Total = g.Sum(o => o.Total) }).OrderByDescending(x => x.Total).Take(10)
                .ToList());
        }

        """;

    private const string Totals = ".GroupBy(by).Select(g => new { g.Key, Total = sum(g) })";

    private const string Logged = "(x => { Console.Write(\"t\" + x.Key + \" \"); return x.Total; })";

    [Theory]
    [InlineData("orders")]
    [InlineData("placed")]
    [InlineData("nothing")]
    [InlineData("single")]
    public void GroupsOrderedByAKeyAnswerAsSystemLinqDoes(string source)
    {
        string[] chains =
        [
            source + ".GroupBy(by).OrderBy(key).Select(g => new { g.Key, Total = sum(g) }).ToList()",
            source + ".GroupBy(by).OrderByDescending(key).Select(g => new { g.Key, Total = sum(g) }).ToArray()",
            source + ".GroupBy(by).OrderBy(count).ThenByDescending(key).ToList()",
            source + ".GroupBy(by).OrderBy(count).ThenBy(key).ToArray()",
            source + ".GroupBy(by).OrderByDescending(sum).Take(3).ToList()",
            source + ".GroupBy(by).OrderBy(sum).Skip(1).Take(2).Select(sum).ToArray()",
            source + ".GroupBy(by).OrderBy(g => g.Key.ToString()).Select(sum).ToList()",
            source + ".GroupBy(by).Where(many).OrderBy(sum).Select(key).ToList()",
            source + ".Where(o => o.Total > 4).GroupBy(by).OrderByDescending(key).Skip(1).ToList()",
            source + ".GroupBy(by).Select(sum).OrderBy(x => x).ToList()",
            source + ".GroupBy(by).Select(sum).OrderByDescending(x => x % 7).Take(2).ToArray()",
            source + ".GroupBy(by, o => o.Total).OrderBy(g => g.Key).Select(g => g.Max()).ToList()",
            source + ".GroupBy(by, (user, found) => user * 100 + found.Count()).OrderByDescending(x => x).ToArray()",
            source + ".GroupBy(by).OrderBy(key, Comparer<int>.Create((x, y) => y - x)).Select(sum).ToList()",
        ];

        Answers(chains);
    }

    [Theory]
    [InlineData("orders")]
    [InlineData("placed")]
    [InlineData("nothing")]
    [InlineData("single")]
    public void AnUnnamedResultOrderedBehindAGroupByAnswersAsSystemLinqDoes(string source)
    {
        string[] chains =
        [
            source + Totals + ".OrderByDescending" + Logged + ".Take(10).ToList()",
            source + Totals + ".OrderByDescending" + Logged + ".ToList()",
            source + Totals + ".OrderBy" + Logged + ".ToArray()",
            source + Totals + ".OrderBy" + Logged + ".ThenByDescending(x => x.Key).Skip(2).ToList()",
            source + Totals + ".OrderBy" + Logged + ".Skip(1).Take(1).ToList()",
            source + Totals + ".OrderBy" + Logged + ".Take(0).ToArray()",
            source + Totals + ".OrderBy" + Logged + ".Skip(20).ToList()",
            source + ".GroupBy(by).Where(many).Select(g => new { g.Key, Total = sum(g) }).OrderBy(x => x.Total)"
                + ".ToList()",
            source + Totals + ".Where(x => x.Total > 10).OrderBy(x => x.Total).Take(2).ToArray()",
            source + ".GroupBy(by, (user, found) => new { user, Count = found.Count() })"
                + ".OrderByDescending(x => x.Count).ThenBy(x => x.user).Take(3).ToList()",
        ];

        Answers(chains);
    }

    [Fact]
    public void ASiteCalledAgainKeepsNothingOfTheCallBeforeIt()
    {
        string[] chains =
        [
            "Store.Top(orders)", "Store.Top(single)", "Store.Top(orders)", "Store.Top(nothing)",
            "Store.Top(orders)",
        ];
        var source = LaterOperatorPrograms.Wrap(chains, Shop) + Records + Repeated;

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(source, "GroupBy");
    }

    [Fact]
    public void ComparersOfTheGroupingAndOfTheOrderingAreAskedAsSystemLinqAsksThem()
    {
        const string Modulo = "EqualityComparer<int>.Create((x, y) => { Console.Write(\"e\" + x + y + \" \");"
            + " return x % 3 == y % 3; }, x => x % 3)";
        const string Backward = "Comparer<int>.Create((x, y) => { Console.Write(\"r\" + x + \",\" + y + \" \");"
            + " return y - x; })";
        string[] chains =
        [
            "orders.GroupBy(by, " + Modulo + ").OrderBy(key).Select(sum).ToList()",
            "placed" + Totals + ".OrderBy(x => x.Total, " + Backward + ").Take(3).ToList()",
            "orders.GroupBy(by).OrderBy(count, " + Backward + ").ThenBy(sum, " + Backward + ").ToArray()",
        ];

        Answers(chains);
    }

    [Fact]
    public void ANullArgumentOrAFailingLambdaFailsAsSystemLinqDoes()
    {
        string[] chains =
        [
            "((Order[])null!).GroupBy(by).OrderBy(key).ToList()",
            "orders.GroupBy((Func<Order, int>)null!).OrderBy(key).ToList()",
            "orders.GroupBy(by).OrderBy((Func<IGrouping<int, Order>, int>)null!).ToArray()",
            "orders.GroupBy(broken).OrderBy(key).ToList()",
            "placed.GroupBy(broken).Select(g => new { g.Key }).OrderBy(x => x.Key).Take(1).ToList()",
            "orders.GroupBy(by).OrderBy(g => g.Key == 9 ? throw new InvalidOperationException() : g.Key).ToList()",
            "orders.GroupBy(by).OrderBy(key).Select(g => g.Key == 9 ? throw new NotSupportedException() : g.Key)"
                + ".ToList()",
            "orders.GroupBy(by).OrderBy(g => new Version(g.Key, 0)).Select(key).ToList()",
            "orders.GroupBy(by).OrderBy(g => new object()).Select(key).ToList()",
        ];

        Answers(chains);
    }

    [Theory]
    [InlineData("orders.GroupBy(by).OrderBy(key).First()")]
    [InlineData("orders.GroupBy(by).OrderBy(key).Count()")]
    [InlineData("orders.GroupBy(by).OrderBy(key).Where(many).ToList()")]
    [InlineData("orders.GroupBy(by).Select(sum).Order().ToList()")]
    [InlineData("orders.GroupBy(by).Skip(1).OrderBy(key).ToList()")]
    [InlineData("orders.GroupBy(by).Select(sum).Distinct().OrderBy(x => x).ToList()")]
    [InlineData("orders.Skip(1).GroupBy(by).OrderBy(key).ToList()")]
    [InlineData("orders.GroupBy(by).OrderBy(key).Select((g, at) => at).ToList()")]
    [InlineData("orders.Select((o, at) => o).GroupBy(by).OrderBy(key).ToList()")]
    [InlineData("orders.GroupBy(by).Select((g, at) => g).OrderBy(key).ToList()")]
    [InlineData("orders.Join(orders, o => o.Id, p => p.Id, (o, p) => o).GroupBy(by).OrderBy(key).ToList()")]
    [InlineData("orders.GroupBy(by).Select(sum).Join(orders, x => x, o => o.Id, (x, o) => x).OrderBy(x => x).ToList()")]
    [InlineData("orders.GroupBy(by).OrderBy(key).Join(orders, g => g.Key, o => o.Id, (g, o) => o.Id).ToList()")]
    [InlineData("orders.Chunk(2).Select(c => c[0]).GroupBy(by).OrderBy(key).ToList()")]
    [InlineData("orders.GroupBy(by).Select(sum).Chunk(2).Select(c => c[0]).OrderBy(x => x).ToList()")]
    [InlineData("orders.GroupBy(by).OrderBy(key).Chunk(2).ToList()")]
    [InlineData("orders.Zip(orders, (o, p) => o).GroupBy(by).OrderBy(key).ToList()")]
    [InlineData("orders.GroupBy(by).Select(sum).Zip(orders, (x, o) => x).OrderBy(x => x).ToList()")]
    [InlineData("orders.GroupBy(by).OrderBy(key).Zip(orders, (g, o) => o.Id).ToList()")]
    public void AShapeOutsideTheFirstStepStaysSystemLinqs(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain], Shop) + Records;

        var run = Harness.Report(source);

        Assert.DoesNotContain(ReportReader.Chains(run.Report), item => item.Outcome == "Intercepted"
            && item.Chain.Contains("GroupBy", StringComparison.Ordinal));
        Parity.AssertSame(Harness.Classic(source), run.Result);
    }

    private static void Answers(IEnumerable<string> chains) =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Shop) + Records, "GroupBy");
}
