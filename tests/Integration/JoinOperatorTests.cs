using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class JoinOperatorTests
{
    private const string Locals = """
        int[] ids = { 1, 2, 3, 2, 9 };
        List<int> many = new() { 2, 4, 2, 1, 7 };
        IEnumerable<int> Lazy(string name, int count)
        {
            Console.Write("open-" + name + " ");
            try
            {
                for (var i = 0; i < count; i++)
                {
                    Console.Write(name + i + " ");
                    yield return i;
                }
            }
            finally
            {
                Console.Write("closed-" + name + " ");
            }
        }

        Func<int, int> ok = x => { Console.Write("o" + x + " "); return x % 4; };
        Func<int, int> ik = x => { Console.Write("i" + x + " "); return x % 4; };
        Func<int, int, int> pair = (x, y) => { Console.Write("r" + x + "," + y + " "); return x * 100 + y; };
        Func<int, IEnumerable<int>, int> group = (x, ys) => x * 100 + ys.Sum() + ys.Count();
        IEqualityComparer<int> eq = new Logged();
        _ = (Func<object[]>)(() => new object[] { ids, many, ok, ik, pair, group, eq, Lazy("u", 0) });

        """;

    private const string Types = """

        sealed class Logged : IEqualityComparer<int>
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

    private const string Keys = """

        readonly record struct Hashed(int Value)
        {
            public override int GetHashCode()
            {
                Console.Write("g" + Value + " ");
                return Value;
            }
        }

        sealed class Throwing : IEqualityComparer<int>
        {
            public bool Equals(int x, int y) => x == y;

            public int GetHashCode(int value) =>
                value == 3 ? throw new InvalidOperationException("hash") : value;
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".ElementAt(2)",
        ".ElementAtOrDefault(99)", ".ElementAt(-1)", ".ToList()", ".ToArray()", ".Sum()", ".Where(p).Count()",
        ".Select(f).ToList()",
    ];

    [Theory]
    [InlineData("a", "Join(ids, ok, ik, pair)")]
    [InlineData("l", "Join(Lazy(\"j\", 6), ok, ik, pair)")]
    [InlineData("a.Where(p)", "Join(many, ok, ik, pair, eq)")]
    [InlineData("a", "Join(none, ok, ik, pair)")]
    [InlineData("a", "Join(fresh, ok, ik, pair)")]
    [InlineData("none", "Join(Lazy(\"j\", 3), ok, ik, pair)")]
    [InlineData("a", "LeftJoin(ids, ok, ik, pair)")]
    [InlineData("l.Select(f)", "LeftJoin(Lazy(\"j\", 2), ok, ik, pair, eq)")]
    [InlineData("a", "LeftJoin(none, ok, ik, pair)")]
    [InlineData("a", "GroupJoin(ids, ok, ik, group)")]
    [InlineData("l", "GroupJoin(Lazy(\"j\", 5), ok, ik, group, eq)")]
    [InlineData("ln", "GroupJoin(many, ok, ik, group)")]
    [InlineData("a", "LeftJoin(none, ok, ik, pair, eq)")]
    [InlineData("a", "GroupJoin(fresh, ok, ik, group, eq)")]
    [InlineData("a", "GroupJoin(new List<int>(), ok, ik, group, eq)")]
    public void EveryWalkedTerminalOverTheJoinAnswersAsSystemLinqDoes(string source, string link)
    {
        var chains = Terminals.Select(terminal => source + "." + link + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Join");
    }

    [Fact]
    public void TheJoinsFailWhereSystemLinqFailsAndWithItsParameter()
    {
        string[] chains =
        [
            "((int[])null!).Join(ids, ok, ik, pair).Count()",
            "a.Join((int[])null!, ok, ik, pair).Count()",
            "a.Join(ids, (Func<int, int>)null!, ik, pair).Count()",
            "a.LeftJoin(ids, ok, (Func<int, int>)null!, pair).Count()",
            "a.GroupJoin(ids, ok, ik, (Func<int, IEnumerable<int>, int>)null!).Count()",
            "a.Join(ids, x => boom(x) ? x : 0, ik, pair).Count()",
            "a.Join(ids, ok, x => boom(x) ? x : 0, pair).Count()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Join");
    }

    [Fact]
    public void AnEmptyInnerArrayStillHashesEveryOuterKey()
    {
        string[] chains =
        [
            "a.LeftJoin(none, ok, ik, pair, new Throwing()).ToList()",
            "a.GroupJoin(fresh, ok, ik, group, new Throwing()).Count()",
            "a.LeftJoin(none, x => new Hashed(x), x => new Hashed(x), pair).ToArray()",
            "a.GroupJoin(none, x => new Hashed(x), x => new Hashed(x), group).ToArray()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types + Keys, "Join");
    }

    [Theory]
    [InlineData("new[] { \"a\", null }.Join(new[] { \"a\", null }, x => x, y => y, (x, y) => x).Count()")]
    [InlineData("a.Join(ids, x => (int?)x, y => (int?)y, pair).Count()")]
    public void AKeyThatMayBeNullStaysSystemLinqs(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain], Locals) + Types;

        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }
}
