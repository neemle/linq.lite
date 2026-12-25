using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReverseOperatorTests
{
    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".Contains(2)",
        ".ToList()", ".ToArray()",
    ];

    [Theory]
    [InlineData("a.Where(p)")]
    [InlineData("a.Select(f)")]
    [InlineData("l.Where(p)")]
    [InlineData("l.Select(f)")]
    [InlineData("none.Where(p)")]
    [InlineData("none.Select(f)")]
    [InlineData("ln.Select(f)")]
    [InlineData("a.Where(p).Select(f)")]
    [InlineData("a.Select(f).Where(p)")]
    [InlineData("l.Where(p).Select(f)")]
    [InlineData("l.Select(f).Where(p).Select(f)")]
    public void EveryAnsweredTerminalOverTheLinkAnswersAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Select(terminal => source + ".Reverse()" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Reverse");
    }

    private static readonly string[] Backward =
    [
        ".Sum()", ".Min()", ".Max()", ".Count(q)", ".Any(q)", ".All(q)", ".First(q)", ".FirstOrDefault(q)",
        ".FirstOrDefault(q, 9)", ".Last(q)", ".LastOrDefault(q)",
    ];

    private static readonly string[] Indexed =
        [".ElementAt(1)", ".ElementAtOrDefault(9)", ".ElementAt(-1)", ".ElementAt(7)"];

    [Theory]
    [InlineData("a")]
    [InlineData("none")]
    [InlineData("l.AsEnumerable()")]
    [InlineData("ln.AsEnumerable()")]
    public void EveryAnsweredTerminalOverABareRootAnswersAsSystemLinqDoes(string source)
    {
        var chains = Terminals.Concat(Backward).Concat(Indexed)
            .Select(terminal => source + ".Reverse()" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Reverse");
    }

    [Theory]
    [InlineData("a.Where(p)")]
    [InlineData("a.Select(f)")]
    [InlineData("l.Where(p)")]
    [InlineData("l.Select(f)")]
    [InlineData("none.Select(f)")]
    [InlineData("l.Where(p).Select(f)")]
    [InlineData("a.Where(x => x > 9)")]
    public void EveryWalkingTerminalBehindAWhereOrASelectAnswersAsSystemLinqDoes(string source)
    {
        var chains = Backward.Select(terminal => source + ".Reverse()" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Reverse");
    }

    [Fact]
    public void APredicateThatWritesTheSourceSeesTheCopySystemLinqTakes()
    {
        string[] chains =
        [
            "a.Reverse().Count(x => { a[0] += 10; Console.Write(x + \" \"); return x > 2; })",
            "l.AsEnumerable().Reverse().Last(x => { l.Add(x); return x < 3; })",
            "l.AsEnumerable().Reverse().First(x => { l.Clear(); return x == 1; })",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "Reverse");
    }

    [Fact]
    public void ANullSourceAndReferenceElementsAnswerAsSystemLinqDoes()
    {
        const string locals = """
            object[] texts = new string[] { "a", "b" };
            int[][] nested = { new[] { 1 }, new[] { 2 } };

            """;
        string[] chains =
        [
            "((int[])null!).Reverse().ToList()",
            "((List<int>)null!).AsEnumerable().Reverse().First()",
            "a.Reverse().First((Func<int, bool>)null!)",
            "texts.Reverse().ToArray()",
            "texts.Reverse().ToList()",
            "texts.Reverse().Contains(\"a\")",
            "nested.Reverse().ToArray()",
            "((IEnumerable<int>)a).Reverse().ToArray()",
            "a.AsEnumerable().Reverse().First()",
            "Enumerable.Reverse(a).ToList()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, locals), "Reverse");
    }

    [Theory]
    [InlineData("a.Reverse().Single()")]
    [InlineData("a.Reverse().Select(f).Count()")]
    [InlineData("a.Where(p).Reverse().ElementAt(0)")]
    [InlineData("a.Where(p).Reverse().Select(f).Count()")]
    public void AShapeThatWouldCopyTheSourceStaysSystemLinqs(string chain)
    {
        var source = $$"""
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            Func<int, bool> p = x => x > 1;
            Func<int, int> f = x => x * 3;
            Console.WriteLine({{chain}});
            """;

        Parity.Untouched(source);
    }
}
