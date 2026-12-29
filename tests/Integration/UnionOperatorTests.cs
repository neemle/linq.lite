using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnionOperatorTests
{
    private const string Program = """
        #nullable disable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3, 4, 5, 2, 1, 6, 3 };
        int[] none = Array.Empty<int>();
        int[] b = { 2, 4, 9, 4, 7 };
        int[] gone = null;
        List<int> l = new() { 1, 2, 3, 4, 5, 2, 1, 6, 3 };
        List<int> ln = new();
        HashSet<int> hs = new() { 3, 5, 8 };
        string[] words = { "a", null, "B", "a", "b", null, "c" };
        string[] more = { "A", null, "d" };
        Func<int, bool> p = x => { Console.Write("p" + x + " "); return x % 2 == 1; };
        Func<int, bool> q = x => { Console.Write("q" + x + " "); return x > 6; };
        Func<int, int> f = x => { Console.Write("f" + x + " "); return x * 3; };
        Func<int, int> key = x => { Console.Write("k" + x + " "); return x % 5; };
        Func<int, int> badKey = x => x == 9 ? throw new InvalidOperationException("key") : x;
        IEqualityComparer<int> eq = new Logged();
        IEqualityComparer<int> nobody = null;
        Func<int, int> noKey = null;

        IEnumerable<int> Read(string name)
        {
            Console.Write("open-" + name + " ");
            try
            {
                Console.Write(name + "4 ");
                yield return 4;
                Console.Write(name + "8 ");
                yield return 8;
            }
            finally
            {
                Console.Write("close-" + name + " ");
            }
        }

        _ = (Func<object[]>)(() => new object[]
        {
            a, none, b, gone, l, ln, hs, words, more, p, q, f, key, badKey, eq, nobody, noKey, Read("z"),
        });
        CHAINS

        static class S
        {
            public static string Text(object value) => value switch
            {
                null => "null",
                List<int> list => "L" + list.Capacity + "[" + string.Join(",", list) + "]",
                string text => text,
                System.Collections.IEnumerable all => "[" + string.Join(",", all.Cast<object>().Select(Text)) + "]",
                _ => value.ToString() ?? "",
            };
        }

        sealed class Logged : IEqualityComparer<int>
        {
            public bool Equals(int x, int y)
            {
                Console.Write("e" + x + y + " ");
                return x % 7 == y % 7;
            }

            public int GetHashCode(int value)
            {
                Console.Write("h" + value + " ");
                return value % 7;
            }
        }
        """;

    private static readonly string[] Walking =
    [
        ".Count()", ".Count(q)", ".Sum()", ".Min()", ".Max()", ".Any(q)", ".All(q)", ".First(q)",
        ".FirstOrDefault(q)", ".Last()", ".Last(q)", ".LastOrDefault()", ".Single()", ".SingleOrDefault()",
        ".Single(q)", ".ToList()", ".ToArray()", ".Aggregate((s, x) => s * 7 + x)",
        ".Aggregate(1, (s, x) => s * 7 + x)", ".Aggregate(1, (s, x) => s * 7 + x, s => s + 1)",
    ];

    private static readonly string[] Asking =
    [
        ".Any()", ".First()", ".FirstOrDefault()", ".ElementAt(1)", ".ElementAtOrDefault(0)", ".Contains(2)",
    ];

    private static readonly string[] Roots = ["a", "l", "none", "ln"];

    [Theory]
    [InlineData("Union(b)")]
    [InlineData("Union(Read(\"r\"))")]
    [InlineData("Union(hs, eq)")]
    public void EveryWalkingTerminalOverUnionAnswersAsSystemLinqDoes(string link) => AssertIntercepted(
        Roots.SelectMany(root => Walking.Select(terminal => root + "." + link + terminal)));

    [Theory]
    [InlineData("UnionBy(b, key)")]
    [InlineData("UnionBy(Read(\"r\"), key, eq)")]
    public void EveryTerminalOverUnionByAnswersAsSystemLinqDoes(string link) => AssertIntercepted(
        Roots.SelectMany(root => Walking.Concat(Asking).Select(terminal => root + "." + link + terminal)));

    [Fact]
    public void UnionBesideOtherLinksReadsItsSequencesInSystemLinqsOrder() => AssertIntercepted(
    [
        "a.Where(p).Union(b).Sum()",
        "a.Select(f).Union(Read(\"r\")).ToList()",
        "a.TakeWhile(x => x < 3).Union(b).ToArray()",
        "l.SkipWhile(x => x < 3).Union(Read(\"r\")).Count()",
        "a.SelectMany(x => Enumerable.Range(x, 2)).Union(b).Last()",
        "a.SelectMany(x => b).TakeWhile(x => x != 9).Union(Read(\"r\")).ToArray()",
        "a.Except(Read(\"x\")).Union(Read(\"y\")).ToList()",
        "l.Union(l).ToArray()",
        "a.Where(p).UnionBy(b, key).Select(f).Where(q).ToList()",
        "a.UnionBy(Read(\"r\"), key).Select(f).Last()",
        "l.UnionBy(b, key).Where(p).First()",
        "a.DistinctBy(key).UnionBy(b, key, eq).Count()",
        "words.Union(more).ToArray()",
        "words.Union(more, StringComparer.OrdinalIgnoreCase).ToList().Count",
        "words.UnionBy(more, w => w, StringComparer.OrdinalIgnoreCase).ToArray()",
    ]);

    [Fact]
    public void TheirFailuresAreSystemLinqsWithTheParameterAndTheMoment() => AssertIntercepted(
    [
        "a.Union(gone).Count()",
        "gone.Union(b).Count()",
        "gone.Union(gone).Count()",
        "a.Where(p).Union(gone).Count()",
        "none.Union(gone).Count()",
        "a.UnionBy(gone, noKey).Count()",
        "a.UnionBy(b, noKey).Count()",
        "a.UnionBy(b, badKey).Count()",
        "a.Union(b, nobody).Count()",
    ]);

    [Theory]
    [InlineData("a.Union(b).Contains(9)")]
    [InlineData("a.Union(b, eq).First()")]
    [InlineData("l.Union(b).ElementAt(0)")]
    [InlineData("a.Union(b).Where(p).Count()")]
    [InlineData("a.Union(b).Union(Read(\"r\")).Count()")]
    [InlineData("a.Skip(1).Union(b).Sum()")]
    [InlineData("a.Take(0).UnionBy(b, key).Count()")]
    [InlineData("a.UnionBy(b, key).Take(2).Sum()")]
    [InlineData("a.Append(1).Union(b).Count()")]
    public void AChainTheUnionCannotFollowIsSystemLinqs(string chain)
    {
        var source = Source([chain]);

        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }

    private static string Source(IEnumerable<string> chains) => Program.Replace(
        "CHAINS",
        string.Join(
            "\n",
            chains.Select((chain, number) =>
                "try { Console.WriteLine(\"" + number + ":\" + S.Text(" + chain + ")); }\n"
                + "catch (Exception e) { Console.WriteLine(\"" + number
                + "!\" + e.GetType().Name + (e is ArgumentException g ? g.ParamName : \"\")); }")),
        StringComparison.Ordinal);

    private static void AssertIntercepted(IEnumerable<string> chains)
    {
        var source = Source(chains);
        var run = Harness.Report(source);
        var read = ReportReader.Chains(run.Report)
            .Where(chain => chain.Chain.Contains("Union", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(read);
        Assert.All(read, chain => Assert.Equal("Intercepted", chain.Outcome));
        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
    }
}
