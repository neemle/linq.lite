using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DefaultIfEmptyOperatorTests
{
    private const string Locals = """
        int[] one = { 3 };
        List<int> evens = new() { 2, 4 };

        """;

    private static readonly string[] Answered =
        LaterOperatorPrograms.Terminals.Where(terminal => terminal != ".Contains(2)").ToArray();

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
            .SelectMany(link => Answered.Select(terminal => source + link + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "DefaultIfEmpty");
    }

    [Theory]
    [InlineData("a.DefaultIfEmpty().Count()")]
    [InlineData("a.Where(p).DefaultIfEmpty().Contains(0)")]
    [InlineData("a.Where(p).DefaultIfEmpty().Select(f).Count()")]
    [InlineData("a.Where(p).DefaultIfEmpty().Append(1).Count()")]
    public void AShapeWithoutAnAnswerStaysSystemLinqs(string chain)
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
