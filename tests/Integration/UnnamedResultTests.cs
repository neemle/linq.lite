using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnnamedResultTests
{
    private const string Shop = """
        User[] users = { new(1, "ann"), new(2, "bo"), new(3, "cy"), new(1, "di") };
        List<User> buyers = new(users);
        Order[] orders = { new(1, 1, 30), new(2, 2, 5), new(3, 1, 12), new(4, 9, 7), new(5, 2, 40) };
        List<Order> placed = new(orders);
        Order[] nothing = Array.Empty<Order>();
        Func<User, int> ok = u => { Console.Write("o" + u.Id + " "); return u.Id; };
        Func<Order, int> ik = o => { Console.Write("i" + o.Id + " "); return o.UserId; };
        Func<Order, int> broken = o => o.Id == 3 ? throw new InvalidOperationException("key") : o.UserId;
        _ = (Func<object[]>)(() => new object[] { users, buyers, orders, placed, nothing, ok, ik, broken });

        """;

    private const string Records = """

        sealed record User(int Id, string Name);

        sealed record Order(int Id, int UserId, int Total);

        """;

    private const string Hidden = """

        static class Store
        {
            private sealed record Row(string? Name, int Total);

            public static string Joined(User[] users, Order[] orders) =>
                S.Text(users.Join(orders, u => u.Id, o => o.UserId, (u, o) => new Row(u.Name, o.Total)).ToList());

            public static string Grouped(List<Order> orders) => S.Text(
                orders.GroupBy(o => o.UserId).Select(g => new Row("g" + g.Key, g.Sum(o => o.Total))).ToArray());

            public static string Missing(List<Order> orders) => S.Text(
                orders.GroupBy(o => o.UserId, (key, found) => new Row("" + key, found.Count())).LastOrDefault());
        }

        """;

    private static readonly string[] Terminals =
    [
        ".ToList()", ".ToArray()", ".ToArray().GetType()", ".Count()", ".Any()", ".First()", ".FirstOrDefault()",
        ".Last()", ".LastOrDefault()",
    ];

    [Theory]
    [InlineData("users.Join(orders, ok, ik, (u, o) => new { u.Name, o.Total })")]
    [InlineData("buyers.Join(placed, ok, ik, (u, o) => new { u.Name, o.Total }, EqualityComparer<int>.Default)")]
    [InlineData("users.LeftJoin(orders, ok, ik, (u, o) => new { u.Name, Total = o?.Total })")]
    [InlineData("users.RightJoin(placed, ok, ik, (u, o) => new { Name = u?.Name, o.Total })")]
    [InlineData("users.GroupJoin(orders, ok, ik, (u, found) => new { u.Name, Count = found.Count() })")]
    [InlineData("users.Join(nothing, ok, ik, (u, o) => new { u.Name, o.Total })")]
    [InlineData("users.Join(orders, u => new { u.Id }, o => new { Id = o.UserId }, (u, o) => new { u.Name, o.Id })")]
    public void AJoinThatMakesAnAnonymousResultAnswersAsSystemLinqDoes(string source) =>
        Answers(source, "Join");

    [Theory]
    [InlineData("orders.GroupBy(ik).Select(g => new { g.Key, Count = g.Count() })")]
    [InlineData("placed.GroupBy(o => o.UserId).Select(g => new { g.Key, Sum = g.Sum(o => o.Total) })")]
    [InlineData("nothing.GroupBy(o => o.UserId).Select(g => new { g.Key, Count = g.Count() })")]
    [InlineData("orders.Where(o => o.Total > 6).GroupBy(o => o.UserId).Where(g => g.Count() > 1)"
        + ".Select(g => new { g.Key, Last = g.Last() })")]
    [InlineData("orders.GroupBy(o => o.UserId, (key, found) => new { key, Count = found.Count() })")]
    [InlineData("placed.GroupBy(o => o.UserId, o => o.Total, (key, totals) => new { key, Sum = totals.Sum() })")]
    [InlineData("orders.GroupBy(o => o.UserId, o => o.Total).Select(g => new { g.Key, Max = g.Max() })")]
    public void AGroupingThatMakesAnAnonymousResultAnswersAsSystemLinqDoes(string source) =>
        Answers(source, "GroupBy");

    [Theory]
    [InlineData("users.Join(orders, ok, ik, (u, o) => new { u.Name, o.Total }).Where(x => x.Total > 6)", "Join")]
    [InlineData("buyers.Join(placed, ok, ik, (u, o) => new { u.Name, o.Total }).Where(x => x.Total > 6)", "Join")]
    [InlineData("users.RightJoin(placed, ok, ik, (u, o) => new { u?.Name, o.Total }).Where(x => x.Name != null)",
        "Join")]
    [InlineData("users.GroupJoin(orders, ok, ik, (u, found) => new { u.Name, Count = found.Count() })"
        + ".Where(x => { Console.Write(\"w\" + x.Count + \" \"); return x.Count > 0; }).Where(x => x.Name != \"bo\")",
        "Join")]
    [InlineData("orders.GroupBy(ik).Select(g => new { g.Key, Count = g.Count() }).Where(x => x.Count > 1)",
        "GroupBy")]
    [InlineData("placed.GroupBy(o => o.UserId, (key, found) => new { key, Count = found.Count() })"
        + ".Where(x => { Console.Write(\"w\" + x.key + \" \"); return x.Count > 1; })", "GroupBy")]
    [InlineData("nothing.GroupBy(o => o.UserId).Select(g => new { g.Key }).Where(x => x.Key > 0)", "GroupBy")]
    public void ALinkThatFiltersAnAnonymousResultAnswersAsSystemLinqDoes(string source, string link) =>
        Answers(source, link);

    [Theory]
    [InlineData("users.Join(orders, ok, ik, (u, o) => new { u.Name, o.Total })", "Join")]
    [InlineData("buyers.Join(placed, ok, ik, (u, o) => new { u.Name, o.Total })", "Join")]
    [InlineData("orders.GroupBy(ik).Select(g => new { g.Key, Count = g.Count() })", "GroupBy")]
    [InlineData("nothing.GroupBy(o => o.UserId).Select(g => new { g.Key })", "GroupBy")]
    public void APredicateOverAnAnonymousResultAnswersAsSystemLinqDoes(string source, string link)
    {
        const string Predicate = "(x => { Console.Write(\"t\" + x + \" \"); return x.ToString()!.Contains('2'); })";
        string[] terminals = [".Count", ".Any", ".All", ".First", ".FirstOrDefault", ".Last", ".LastOrDefault"];
        var chains = terminals.Select(terminal => source + terminal + Predicate);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Shop) + Records, link);
    }

    [Fact]
    public void ANullPredicateOrAFailingOneBehindTheMakingLinkFailsAsSystemLinqDoes()
    {
        const string Joined = ".Join(orders, ok, ik, (u, o) => new { u.Name, o.Total })";
        string[] chains =
        [
            "users" + Joined + ".Where(x => x.Total > 6).Count(null!)",
            "users" + Joined + ".Where(x => x.Total > 6).First(null!)",
            "buyers" + Joined + ".Where(x => x.Total == 5 ? throw new InvalidOperationException() : true).ToList()",
            "users" + Joined + ".Where(x => x.Total > 99).First()",
            "((User[])null!)" + Joined + ".Where(x => x.Total > 6).ToList()",
            "((User[])null!)" + Joined + ".Count(x => x.Total > 6)",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Shop) + Records, "Join");
    }

    [Fact]
    public void ANullArgumentOrAFailingKeyFailsAsSystemLinqDoes()
    {
        string[] chains =
        [
            "((User[])null!).Join(orders, ok, ik, (u, o) => new { u.Name, o.Total }).ToList()",
            "users.Join((Order[])null!, ok, ik, (u, o) => new { u.Name, o.Total }).ToList()",
            "users.Join(orders, ok, (Func<Order, int>)null!, (u, o) => new { u.Name, o.Total }).Count()",
            "users.Join(orders, ok, broken, (u, o) => new { u.Name, o.Total }).ToArray()",
            "((Order[])null!).GroupBy(o => o.UserId).Select(g => new { g.Key }).ToList()",
            "orders.GroupBy(broken).Select(g => new { g.Key }).ToList()",
            "orders.GroupBy((Func<Order, int>)null!).Select(g => new { g.Key }).ToList()",
            "nothing.GroupBy(o => o.UserId).Select(g => new { g.Key }).First()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Shop) + Records, "GroupBy");
    }

    [Fact]
    public void APrivateResultTypeIsMadeAsSystemLinqMakesIt()
    {
        string[] chains =
        [
            "Store.Joined(users, orders)", "Store.Grouped(placed)", "Store.Missing(placed)",
        ];
        var source = LaterOperatorPrograms.Wrap(chains, Shop) + Records + Hidden;

        var run = Harness.Report(source);

        var made = ReportReader.Chains(run.Report)
            .Where(chain => chain.Chain.Contains("Join", StringComparison.Ordinal)
                || chain.Chain.Contains("GroupBy", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(3, made.Count);
        Assert.All(made, chain => Assert.Equal("Intercepted", chain.Outcome));
        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
    }

    [Theory]
    [InlineData("users.Join(orders, ok, ik, (u, o) => new { u.Name }).Select(x => x.Name).ToList()")]
    [InlineData("users.Join(orders, ok, ik, (u, o) => new { u.Name }).Where((x, i) => i > 0).ToList()")]
    [InlineData("users.Join(orders, ok, ik, (u, o) => new { u.Name }).Single(x => x.Name == \"cy\")")]
    [InlineData("users.Join(orders, ok, ik, (u, o) => (o.Total, Named: new { u.Name })).ToList()")]
    [InlineData("users.Select(u => new { u.Id }).Join(orders, u => u.Id, ik, (u, o) => u.Id).ToList()")]
    [InlineData("orders.GroupBy(o => new { o.UserId }).Select(g => new { g.Key.UserId }).ToList()")]
    public void AnUnnamedTypeReadPastTheLinkThatMakesItStaysSystemLinqs(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain], Shop) + Records;

        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }

    private static void Answers(string source, string link)
    {
        var chains = Terminals.Select(terminal => source + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Shop) + Records, link);
    }
}
