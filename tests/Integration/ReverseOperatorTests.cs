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

    [Theory]
    [InlineData("a.Where(p).Reverse().Sum()")]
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
