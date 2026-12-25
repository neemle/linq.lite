using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SelectManyOperatorTests
{
    private const string Locals = """
        IEnumerable<int> Lazy(int n)
        {
            try
            {
                for (var i = 0; i < n % 3; i++)
                {
                    Console.Write("z" + i + " ");
                    yield return n * 10 + i;
                }
            }
            finally
            {
                Console.Write("disposed" + n + " ");
            }
        }

        """;

    private static readonly string[] Walked =
    [
        ".Sum()", ".Min()", ".Max()", ".Any()", ".Any(q)", ".All(q)", ".First()", ".FirstOrDefault()", ".First(q)",
        ".Last()", ".LastOrDefault()", ".Single()", ".ElementAt(2)", ".ElementAtOrDefault(99)", ".ElementAt(-1)",
        ".Count(q)", ".Aggregate((s, x) => s * 7 + x)", ".Where(p).Count()", ".Where(p).ToList()",
        ".Select(f).ToArray()", ".Select(f).Sum()", ".TakeWhile(q).Sum()",
    ];

    [Theory]
    [InlineData("a", "Lazy(x)")]
    [InlineData("l", "Lazy(x)")]
    [InlineData("a", "new[] { x, x + 1 }")]
    [InlineData("a.Where(p)", "new List<int> { x }")]
    [InlineData("l.Select(f)", "Lazy(x)")]
    [InlineData("none", "Lazy(x)")]
    public void EveryWalkedTerminalAnswersAsSystemLinqDoes(string source, string inner)
    {
        var chains = Walked.Select(terminal => source + ".SelectMany(x => " + inner + ")" + terminal);

        // A local function no chain of the row calls is a warning, and the harness builds with warnings as errors.
        var locals = inner.StartsWith("Lazy", StringComparison.Ordinal) ? Locals : string.Empty;

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, locals), "SelectMany");
    }

    [Theory]
    [InlineData("a.SelectMany(x => new[] { x }).Append(1).Count()")]
    [InlineData("a.SelectMany(x => new[] { x }).Where(x => x > 1).Concat(a).ToList()")]
    [InlineData("a.SelectMany(x => new[] { x }).Distinct().Contains(1)")]
    public void ALinkOrTerminalThatAsksTheInnerSequencesStaysSystemLinqs(string chain)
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
    public void ThePositionAndTheFailuresAreSystemLinqs()
    {
        string[] chains =
        [
            "a.SelectMany((x, i) => Lazy(x + i)).Sum()",
            "l.SelectMany((x, i) => new[] { x, i }).Where(p).ToList()",
            "((int[])null!).SelectMany(x => Lazy(x)).Sum()",
            "a.SelectMany((Func<int, IEnumerable<int>>)null!).Sum()",
            "a.SelectMany(x => (int[])null!).Sum()",
            "a.SelectMany(x => Lazy(x)).Select(x => boom(x % 7) ? x : 0).Count(q)",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "SelectMany");
    }
}
