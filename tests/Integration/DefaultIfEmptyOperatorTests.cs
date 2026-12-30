using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DefaultIfEmptyOperatorTests
{
    private const string Locals = """
        int[] one = { 3 };
        List<int> evens = new() { 2, 4 };

        """;

    // An element whose Equals is asymmetric in its log, so the order of the arguments shows.
    private const string Logged = """
        K sought = new(5);
        K spare = new(1);
        K[] keys = { new K(1), new K(2) };
        List<K> listed = new() { new K(1), new K(2) };
        List<K> unlisted = new();

        """;

    private const string Key = """

        sealed class K(int v)
        {
            public override bool Equals(object? other)
            {
                Console.Write("E(" + v + "," + other + ") ");
                return other is K key && key.ToString() == ToString();
            }

            public override int GetHashCode() => v;

            public override string ToString() => "K" + v;
        }
        """;

    [Theory]
    [InlineData("a.Where(p)")]
    [InlineData("a.Select(f)")]
    [InlineData("evens.Where(p)")]
    [InlineData("evens.Select(f)")]
    [InlineData("one.Where(p)")]
    [InlineData("none.Where(p)")]
    [InlineData("none.Select(f)")]
    [InlineData("ln.Where(p)")]
    [InlineData("a.Where(p).Select(f)")]
    [InlineData("a.Select(f).Where(p)")]
    [InlineData("l.Select(f).Where(p).Select(f)")]
    [InlineData("evens.Where(p).Select(f)")]
    public void EveryTerminalOverTheLinkAnswersAsSystemLinqDoes(string source)
    {
        var chains = new[] { ".DefaultIfEmpty()", ".DefaultIfEmpty(7)" }
            .SelectMany(link => LaterOperatorPrograms.Terminals.Select(terminal => source + link + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "DefaultIfEmpty");
    }

    [Fact]
    public void OverAListAWindowAndATakeOfNoneTheLinkAnswersAsSystemLinqDoes()
    {
        string[] sources = ["l", "ln", "l.Skip(9)", "a.Skip(2).Take(3)", "a.Where(p).Skip(9)", "a.Take(0)"];
        var chains = sources.SelectMany(source =>
            LaterOperatorPrograms.Terminals.Select(terminal => source + ".DefaultIfEmpty(7)" + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "DefaultIfEmpty");
    }

    [Theory]
    [InlineData("a", "none")]
    [InlineData("l.Select(f)", "a.Skip(9)")]
    public void AWhereOrASelectBehindTheLinkAnswersAsSystemLinqDoes(string one, string other)
    {
        string[] links =
        [
            ".DefaultIfEmpty(7).Where(q)", ".DefaultIfEmpty().Select(f)", ".DefaultIfEmpty(3).Select(f).Where(q)",
        ];
        var chains = new[] { one, other }.SelectMany(source => links.SelectMany(link =>
            LaterOperatorPrograms.Terminals.Append(".Last(q)").Select(terminal => source + link + terminal)));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "DefaultIfEmpty");
    }

    [Fact]
    public void ContainsAsksEqualsInSystemLinqsOrder()
    {
        string[] sources =
        [
            "listed", "unlisted", "keys.Where(k => true)", "keys.Where(k => false)", "keys.Select(k => k)",
            "keys.Skip(1)", "keys.Skip(2)",
        ];
        var chains = sources.Select(source => source + ".DefaultIfEmpty(spare).Contains(sought)");

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Logged) + Key, "DefaultIfEmpty");
    }

    [Fact]
    public void ANullDefaultAndReferenceAndNullableElementsAnswerAsSystemLinqDoes()
    {
        const string locals = """
            List<string?> words = new() { "a", null };
            List<string?> silent = new();
            List<int?> holes = new();

            """;
        string[] chains =
        [
            "words.DefaultIfEmpty(null).First()", "silent.DefaultIfEmpty(null).ToList()",
            "silent.DefaultIfEmpty(\"z\").ToArray()", "silent.DefaultIfEmpty().Contains(null)",
            "words.Where(w => w == null).DefaultIfEmpty(\"z\").Single()", "holes.DefaultIfEmpty().Max()",
            "holes.DefaultIfEmpty().Sum()", "holes.DefaultIfEmpty(4).Last()",
            "((List<int>)null!).DefaultIfEmpty().Count()", "a.Where(boom).DefaultIfEmpty().ToList()",
            "l.DefaultIfEmpty().Select(x => { l.Add(x); return x; }).Sum()",
            "l.DefaultIfEmpty().ElementAt(99)", "l.DefaultIfEmpty().Single()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, locals), "DefaultIfEmpty");
    }

    [Theory]
    [InlineData("a.DefaultIfEmpty().Count()")]
    [InlineData("new int[0].DefaultIfEmpty().First()")]
    [InlineData("a.Where(p).DefaultIfEmpty().Append(1).Count()")]
    [InlineData("a.Where(p).DefaultIfEmpty().Skip(1).Count()")]
    [InlineData("T.Count(new int[0])")]
    [InlineData("T.Count(a)")]
    public void AShapeWithoutAnAnswerStaysSystemLinqs(string chain)
    {
        var source = $$"""
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            Func<int, bool> p = x => x > 1;
            Console.WriteLine({{chain}});

            static class T
            {
                public static int Count<TItem>(TItem[] items) => items.DefaultIfEmpty().Count();
            }
            """;

        Parity.Untouched(source);
    }
}
