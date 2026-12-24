using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ZipOperatorTests
{
    private const string Locals = """
        int[] two = { 10, 20 };
        List<int> many = new() { 7, 8, 9, 10, 11, 12, 13, 14, 15 };
        IEnumerable<int> Lazy()
        {
            try
            {
                Console.Write("start ");
                for (var i = 0; i < 4; i++)
                {
                    Console.Write("z" + i + " ");
                    yield return i;
                }
            }
            finally
            {
                Console.Write("disposed ");
            }
        }

        """;

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".ElementAt(2)",
        ".ElementAtOrDefault(9)", ".ToList()", ".ToArray()",
        ".Where(t => { Console.Write(\"w\" + t.First); return t.Second > 1; }).Count()",
        ".Select(t => t.First * 100 + t.Second).Sum()",
    ];

    [Theory]
    [InlineData("a", "two")]
    [InlineData("a", "many")]
    [InlineData("a", "Lazy()")]
    [InlineData("l", "none")]
    [InlineData("l", "Lazy()")]
    [InlineData("none", "Lazy()")]
    [InlineData("a.Where(p)", "two")]
    [InlineData("l.Select(f)", "Lazy()")]
    public void EveryTerminalOverTheLinkAnswersAsSystemLinqDoes(string source, string second)
    {
        var chains = Terminals.Select(terminal => source + ".Zip(" + second + ")" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Zip");
    }

    [Fact]
    public void ASecondZipInOneChainStaysSystemLinqs()
    {
        const string source = """
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            int[] b = { 4, 5 };
            Console.WriteLine(a.Zip(b).Zip(a).Count());
            """;

        Parity.Untouched(source);
    }

    [Theory]
    [InlineData("a.Take(0).Zip(a).Count()")]
    [InlineData("a.Skip(1).Zip(a).ToList()")]
    [InlineData("a.SelectMany(x => new[] { x }).Zip(a).Count()")]
    [InlineData("a.Zip(a).Append((1, 2)).Count()")]
    public void ALinkThatWouldChangeTheOrderOfTheCursorsStaysSystemLinqs(string chain)
    {
        var source = $$"""
            using System;
            using System.Linq;

            int[] a = { 1, 2, 3 };
            Console.WriteLine({{chain}});
            """;

        Parity.Untouched(source);
    }

    [Fact]
    public void TheLinkFailsWhereSystemLinqFails()
    {
        string[] chains =
        [
            "((int[])null!).Zip(two).Count()",
            "a.Zip((int[])null!).Count()",
            "((List<int>)null!).Zip((int[])null!).Count()",
            "a.Zip(Lazy()).Select(t => boom(t.First)).Count()",
            "a.Zip(many).Select(t => { if (t.First == 2) { many.Add(1); } return t.Second; }).Sum()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "Zip");
    }
}
