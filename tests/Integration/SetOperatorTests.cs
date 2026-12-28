using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SetOperatorTests
{
    private const string Program = """
        #nullable disable
        using System;
        using System.Collections.Generic;
        using System.Linq;

        int[] a = { 1, 2, 3, 4, 5, 2, 1, 6, 3 };
        int[] none = Array.Empty<int>();
        int[] fresh = new int[0];
        int[] b = { 2, 4, 9, 4 };
        int[] c = { 1, 6, 6 };
        int[] gone = null;
        List<int> l = new() { 1, 2, 3, 4, 5, 2, 1, 6, 3 };
        List<int> ln = new();
        HashSet<int> hs = new() { 3, 5 };
        string[] words = { "a", null, "B", "a", "b", null, "c" };
        string[] cut = { "A", null };
        Func<int, bool> p = x => { Console.Write("p" + x + " "); return x % 2 == 1; };
        Func<int, bool> q = x => { Console.Write("q" + x + " "); return x < 4; };
        Func<int, int> f = x => { Console.Write("f" + x + " "); return x * 3; };
        Func<int, int> key = x => { Console.Write("k" + x + " "); return x % 3; };
        Func<int, int> badKey = x => x == 3 ? throw new InvalidOperationException("key") : x;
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
                Console.Write(name + "1 ");
                yield return 1;
            }
            finally
            {
                Console.Write("close-" + name + " ");
            }
        }

        _ = (Func<object[]>)(() => new object[] { gone, noKey, nobody, Read("z") });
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
                return x % 5 == y % 5;
            }

            public int GetHashCode(int value)
            {
                Console.Write("h" + value + " ");
                return value % 5;
            }
        }
        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Count(q)", ".Sum()", ".Min()", ".Max()", ".Any()", ".Any(q)", ".All(q)", ".First()",
        ".First(q)", ".FirstOrDefault()", ".FirstOrDefault(q)", ".Last()", ".Last(q)", ".LastOrDefault()",
        ".Single()", ".SingleOrDefault()", ".Single(q)", ".ElementAt(1)", ".ElementAtOrDefault(9)",
        ".ElementAt(-1)", ".Contains(2)", ".ToList()", ".ToArray()", ".Aggregate((s, x) => s * 7 + x)",
        ".Aggregate(1, (s, x) => s * 7 + x)", ".Aggregate(1, (s, x) => s * 7 + x, s => s + 1)",
    ];

    private static readonly string[] Roots = ["a", "l", "none", "fresh", "ln"];

    [Theory]
    [InlineData("Except(b)")]
    [InlineData("Intersect(b)")]
    [InlineData("Except(Read(\"r\"))")]
    [InlineData("Intersect(Read(\"r\"))")]
    [InlineData("Except(hs, eq)")]
    [InlineData("Intersect(b, eq)")]
    [InlineData("ExceptBy(b, key)")]
    [InlineData("IntersectBy(c, key)")]
    [InlineData("ExceptBy(Read(\"r\"), key, eq)")]
    [InlineData("IntersectBy(b, key, eq)")]
    [InlineData("DistinctBy(key)")]
    [InlineData("DistinctBy(key, eq)")]
    public void EveryTerminalOverTheSetLinkAnswersAsSystemLinqDoes(string link) => AssertIntercepted(
        Roots.SelectMany(root => Terminals.Select(terminal => root + "." + link + terminal)));

    [Fact]
    public void TheSetLinksBesideOtherLinksReadTheirSequencesInSystemLinqsOrder() => AssertIntercepted(
    [
        "a.Where(p).Except(b).Select(f).Sum()",
        "l.Select(f).Intersect(Read(\"r\")).Where(q).ToList()",
        "a.Except(Read(\"x\")).Except(Read(\"y\")).ToArray()",
        "a.Intersect(Read(\"x\")).Except(Read(\"y\"), eq).Count()",
        "l.ExceptBy(Read(\"x\"), key).IntersectBy(Read(\"y\"), key).ToList()",
        "a.Skip(1).Except(b).First()",
        "l.Except(b).Skip(1).Take(2).ToArray()",
        "l.Except(b).Take(0).Sum()",
        "a.Where(p).Intersect(c).Where(q).FirstOrDefault()",
        "a.Except(a).Count()",
        "l.Intersect(l).ToArray()",
        "a.Except(b).ElementAtOrDefault(-1)",
        "a.Where(p).DistinctBy(key).Where(q).ToList()",
        "l.DistinctBy(key).DistinctBy(f, eq).ToArray()",
        "a.DistinctBy(key).Except(Read(\"x\")).First()",
        "a.Skip(1).DistinctBy(key).Take(2).Sum()",
    ]);

    [Fact]
    public void ReferenceElementsAndNullsAreSetsAsSystemLinqSeesThem() => AssertIntercepted(
    [
        "words.Except(cut).ToArray()",
        "words.Intersect(cut).Count()",
        "words.Except(cut, StringComparer.OrdinalIgnoreCase).ToList().Count",
        "words.Intersect(cut, StringComparer.OrdinalIgnoreCase).ToArray()",
        "words.ExceptBy(cut, w => w).ToArray()",
        "words.IntersectBy(cut, w => w, StringComparer.OrdinalIgnoreCase).Last()",
        "words.Except(words.Where(w => w == \"a\").ToArray()).First()",
    ]);

    [Fact]
    public void TheirFailuresAreSystemLinqsWithTheParameterAndTheMoment() => AssertIntercepted(
    [
        "a.Except(gone).Count()",
        "a.Intersect(gone).Count()",
        "gone.Except(b).Count()",
        "gone.Intersect(gone).Count()",
        "a.ExceptBy(gone, key).Count()",
        "a.ExceptBy(b, noKey).Count()",
        "a.IntersectBy(gone, noKey).Count()",
        "a.Where(p).Except(gone).Count()",
        "a.Select(f).ExceptBy(b, noKey).Count()",
        "none.Except(gone).Count()",
        "none.ExceptBy(b, noKey).Count()",
        "a.ExceptBy(b, badKey).Count()",
        "a.Except(b, nobody).Count()",
        "gone.DistinctBy(noKey).Count()",
        "none.DistinctBy(noKey).Count()",
        "a.DistinctBy(noKey).Count()",
        "a.DistinctBy(badKey).Count()",
    ]);

    [Theory]
    [InlineData("a.Take(0).Except(Read(\"r\")).Count()")]
    [InlineData("a.Select(f).Skip(99).Except(Read(\"r\")).Count()")]
    [InlineData("l.Take(2).Intersect(b).ToArray()")]
    [InlineData("a.Except(b).Append(1).Count()")]
    [InlineData("a.Append(1).Except(b).Count()")]
    [InlineData("a.Except(b).Concat(c).Sum()")]
    [InlineData("a.Except(b).Take(0).Except(Read(\"r\")).Count()")]
    [InlineData("a.Except(b).Take(2).Skip(5).Intersect(Read(\"r\")).Count()")]
    [InlineData("a.Intersect(b).Take(0).ExceptBy(Read(\"r\"), key).Count()")]
    [InlineData("a.Except(b).Take(0).IntersectBy(Read(\"r\"), key).Count()")]
    public void AChainTheSetCannotFollowIsSystemLinqs(string chain)
    {
        var source = Source([chain]);

        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }

    // System.Linq reads the second sequence whole before its first element, over a source a count emptied too.
    private const string Thrown = """

        sealed class Thrown : IEnumerable<int>
        {
            public IEnumerator<int> GetEnumerator()
            {
                Console.Write("read-thrown ");
                yield return 4;
                throw new InvalidOperationException("second");
            }

            System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        }

        """;

    [Theory]
    [InlineData("a.Take(0).Except(new Thrown()).Count()")]
    [InlineData("a.Except(b).Take(0).Except(new Thrown()).Count()")]
    [InlineData("a.Except(b).Take(2).Skip(5).Intersect(new Thrown()).Count()")]
    [InlineData("a.Intersect(b).Take(0).ExceptBy(new Thrown(), key).Count()")]
    [InlineData("a.Except(b).Take(0).IntersectBy(new Thrown(), key).Count()")]
    public void ASecondSequenceThatThrowsBehindACountRaisesAsSystemLinqRaisesIt(string chain)
    {
        var source = Source([chain]) + Thrown;
        var classic = Harness.Classic(source);

        Assert.Contains("read-thrown 0!InvalidOperationException", classic.Output, StringComparison.Ordinal);
        Parity.AssertSame(classic, Harness.Run(source));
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
            .Where(chain => chain.Chain.Contains("Except", StringComparison.Ordinal)
                || chain.Chain.Contains("Intersect", StringComparison.Ordinal)
                || chain.Chain.Contains("DistinctBy", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(read);
        Assert.All(read, chain => Assert.Equal("Intercepted", chain.Outcome));
        Parity.AssertIntercepted(Harness.Classic(source), run.Result);
    }
}
