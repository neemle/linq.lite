using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GroupBySelectorTests
{
    private const string Locals = """
        string?[] words = { "b", null, "a", "B", null, "c", "a" };
        List<int> many = Enumerable.Range(0, 40).Select(x => x * 7 % 31).ToList();
        Func<int, int> key = x => { Console.Write("k" + x + " "); return x % 3; };
        Func<int, string> item = x => { Console.Write("i" + x + " "); return "v" + x; };
        Func<int, IEnumerable<int>, string> made = (k, group) =>
        {
            Console.Write("r" + k + " ");
            return k + ":" + group.GetType().Name + ((int[])group).Length + "[" + string.Join(";", group) + "]";
        };
        Func<int, IEnumerable<string>, string> named = (k, group) =>
        {
            Console.Write("n" + k + " ");
            return k + ":" + group.GetType().Name + ((string[])group).Length + "[" + string.Join(";", group) + "]";
        };
        Func<IGrouping<int, string>, string> show = g =>
        {
            Console.Write("s" + g.Key + " ");
            return g.Key + ":" + string.Join(";", g);
        };
        Func<string, bool> odd = s => { Console.Write("b" + s + " "); return s.Length % 2 == 1; };
        IEqualityComparer<int> eq = new Logged();
        IEqualityComparer<int> none0 = null!;
        _ = (Func<object[]>)(() => new object[] { words, many, key, item, made, named, show, odd, eq, none0 });

        """;

    private const string Types = """

        sealed class Logged : IEqualityComparer<int>
        {
            public bool Equals(int x, int y)
            {
                Console.Write("e" + x + "," + y + " ");
                return x % 2 == y % 2;
            }

            public int GetHashCode(int value)
            {
                Console.Write("h" + value + " ");
                return value % 2;
            }
        }

        """;

    private static readonly string[] Plain =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".ElementAt(1)",
        ".ElementAtOrDefault(99)", ".ElementAt(-1)", ".Single()", ".ToList()", ".ToArray()",
    ];

    private static readonly string[] Results =
    [
        .. Plain, ".Count(odd)", ".Where(odd).ToList()", ".Select(s => s + \"!\").Last()",
        ".Select(s => s + \"!\").ElementAt(1)", ".Select(s => s + \"!\").Count()",
        ".Select(s => s + \"!\").Any()", ".Where(odd).Select(s => s + \"!\").ToArray()", ".Contains(\"x\")",
        ".TakeWhile(odd).Count()",
    ];

    private static readonly string[] Groups =
    [
        .. Plain, ".Select(show).ToList()", ".Select(show).Last()", ".Select(show).ElementAt(1)",
        ".Select(show).Count()",
    ];

    [Theory]
    [InlineData("a", "GroupBy(key, made)")]
    [InlineData("l", "GroupBy(key, made)")]
    [InlineData("many", "GroupBy(key, made, eq)")]
    [InlineData("a.Where(p)", "GroupBy(key, made, none0)")]
    [InlineData("a", "GroupBy(key, item, named)")]
    [InlineData("many.Select(f)", "GroupBy(key, item, named, eq)")]
    [InlineData("none", "GroupBy(key, made)")]
    [InlineData("ln", "GroupBy(key, item, named)")]
    public void EveryTerminalOverAResultSelectorAnswersAsSystemLinqDoes(string source, string link)
    {
        Assert(Results.Select(terminal => source + "." + link + terminal));
    }

    [Theory]
    [InlineData("a", "GroupBy(key, item)")]
    [InlineData("l", "GroupBy(key, item, eq)")]
    [InlineData("a.Where(p)", "GroupBy(key, item, none0)")]
    [InlineData("none", "GroupBy(key, item)")]
    public void EveryTerminalOverAnElementSelectorAnswersAsSystemLinqDoes(string source, string link)
    {
        Assert(Groups.Select(terminal => source + "." + link + terminal));
    }

    [Fact]
    public void AComparerIsCalledAsSystemLinqCallsItAndANullOneIsTheDefault()
    {
        string[] chains =
        [
            "many.GroupBy(key, eq).Select(g => g.Key + \":\" + g.Count()).ToList()",
            "many.GroupBy(x => x, eq).Count()",
            "words.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Select(g => g.Key + \"=\" + g.Count()).ToArray()",
            "words.GroupBy(x => x, x => x, (k, g) => k + g.Count(), StringComparer.OrdinalIgnoreCase).ToList()",
            "words.GroupBy(x => x, (IEqualityComparer<string?>?)null).Count()",
        ];

        Assert(chains);
    }

    [Fact]
    public void AResultSelectorKeepsAnArrayOfItsOwn()
    {
        string[] chains =
        [
            "((Func<string>)(() => { var kept = a.GroupBy(x => x % 2, (k, g) => (int[])g).ToArray(); "
                + "kept[0][0] = 9; return kept[0].Length + \",\" + kept[1][0] + \",\" + a[0] + \",\" "
                + "+ ReferenceEquals(kept[0], kept[1]); }))()",
            "a.GroupBy(x => x % 3, (k, g) => { a[6] = 100; return string.Join(\",\", g); }).ToList()",
        ];

        Assert(chains);
    }

    [Fact]
    public void TheSelectorOverloadsFailWhereSystemLinqFailsAndWithItsParameter()
    {
        string[] chains =
        [
            "((int[])null!).GroupBy(key, made).Count()",
            "a.GroupBy((Func<int, int>)null!, made).Count()",
            "a.GroupBy(key, (Func<int, string>)null!).Count()",
            "a.GroupBy(key, (Func<int, IEnumerable<int>, string>)null!).ToList()",
            "a.GroupBy(key, (Func<int, string>)null!, named).ToArray()",
            "none.GroupBy(key, item, (Func<int, IEnumerable<string>, string>)null!).Any()",
            "a.GroupBy((Func<int, int>)null!, (Func<int, string>)null!).Count()",
            "a.GroupBy(x => x, x => boom(x) ? x : 0).First()",
            "a.GroupBy(x => x, (k, g) => boom(k) ? k : 0).Any()",
            "a.GroupBy(x => x, (k, g) => boom(k) ? k : 0).Count()",
            "a.GroupBy(x => x, (k, g) => boom(k) ? k : 0).Last()",
        ];

        Assert(chains);
    }

    private static void Assert(IEnumerable<string> chains) =>
        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "GroupBy");
}
