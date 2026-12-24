using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ResultSelectorOperatorTests
{
    private const string Locals = """
        int[] two = { 10, 20 };
        List<int> many = new() { 7, 8, 9, 10, 11, 12, 13, 14, 15 };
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

        Func<int, int, int> pair = (x, y) => { Console.Write("r" + x + "," + y + " "); return x * 100 + y; };
        _ = (Func<object[]>)(() => new object[] { two, many, pair, Lazy("u", 0) });

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".Single()",
        ".ElementAt(2)", ".ElementAtOrDefault(99)", ".ElementAt(-1)", ".ToList()", ".ToArray()", ".Sum()", ".Max()",
        ".Where(p).Count()", ".Select(f).ToList()", ".Where(p).Take(2).Sum()",
    ];

    [Theory]
    [InlineData("a", "Zip(two, pair)")]
    [InlineData("l", "Zip(Lazy(\"z\", 4), pair)")]
    [InlineData("a.Where(p)", "Zip(many, pair)")]
    [InlineData("none", "Zip(Lazy(\"z\", 4), pair)")]
    [InlineData("a", "SelectMany(x => Lazy(\"s\" + x, x % 3), pair)")]
    [InlineData("l.Select(f)", "SelectMany(x => new[] { x, x + 1 }, pair)")]
    [InlineData("a.Where(p)", "SelectMany((x, i) => Lazy(\"i\" + i, x % 3), pair)")]
    [InlineData("none", "SelectMany(x => Lazy(\"e\", 2), pair)")]
    public void EveryWalkedTerminalOverTheLinkAnswersAsSystemLinqDoes(string source, string link)
    {
        var chains = Terminals.Select(terminal => source + "." + link + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), link[..link.IndexOf('(')]);
    }

    [Theory]
    [InlineData("a", "two", "many")]
    [InlineData("l", "Lazy(\"x\", 3)", "Lazy(\"y\", 9)")]
    [InlineData("a.Select(f)", "many", "Lazy(\"y\", 2)")]
    [InlineData("none", "Lazy(\"x\", 3)", "two")]
    public void ThreeSequencesAreZippedAsSystemLinqZipsThem(string source, string second, string third)
    {
        var link = source + ".Zip(" + second + ", " + third + ")";
        string[] chains =
        [
            link + ".Count()", link + ".ToList().Count", link + ".ToArray().Length", link + ".First().Third",
            link + ".Select(t => t.First * 100 + t.Second * 10 + t.Third).Sum()", link + ".Last().Second",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Zip");
    }

    [Fact]
    public void TheLinksFailWhereSystemLinqFailsAndWithItsParameter()
    {
        string[] chains =
        [
            "((int[])null!).Zip(two, pair).Count()",
            "a.Zip((int[])null!, pair).Count()",
            "a.Zip(two, (Func<int, int, int>)null!).Count()",
            "a.Zip((int[])null!, two).Count()",
            "a.Zip(two, (int[])null!).Count()",
            "a.SelectMany((Func<int, IEnumerable<int>>)null!, pair).Sum()",
            "a.SelectMany(x => two, (Func<int, int, int>)null!).Sum()",
            "((List<int>)null!).SelectMany(x => two, pair).Sum()",
            "a.SelectMany(x => (int[])null!, pair).Sum()",
            "a.SelectMany(x => Lazy(\"b\", 2), (x, y) => boom(x) ? y : 0).Sum()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), ".");
    }
}
