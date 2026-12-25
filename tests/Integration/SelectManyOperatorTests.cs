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

    private static readonly string[] Asking =
        [".Count()", ".ToList()", ".ToArray()", ".Contains(2)", ".Contains(99)"];

    // Past the scratch and past a segment, over each way a collection is added to System.Linq's builder.
    [Theory]
    [InlineData("a", "new int[x * 7]")]
    [InlineData("l", "new List<int>(new int[x * 7])")]
    [InlineData("a", "new HashSet<int> { x, x + 1, x + 2 }")]
    [InlineData("l", "new LinkedList<int>(new int[x * 5])")]
    [InlineData("a.Where(p)", "Lazy(x)")]
    [InlineData("l.Select(f)", "new[] { x, x + 1 }")]
    [InlineData("none", "Lazy(x)")]
    [InlineData("a.Where(x => x > 9)", "new[] { x }")]
    public void EveryTerminalThatAsksTheInnerSequencesAnswersAsSystemLinqDoes(string source, string inner)
    {
        var chains = Asking.Select(terminal => source + ".SelectMany(x => " + inner + ")" + terminal);
        var locals = inner.StartsWith("Lazy", StringComparison.Ordinal) ? Locals : string.Empty;

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, locals), "SelectMany");
    }

    [Theory]
    [InlineData("a.Skip(1)")]
    [InlineData("a.Where(p).Take(3)")]
    [InlineData("l.Skip(2).Where(p)")]
    [InlineData("a.Where(p).Select(f)")]
    [InlineData("a.Distinct()")]
    [InlineData("a.TakeWhile(q)")]
    [InlineData("a.SelectMany(x => new[] { x, x })")]
    [InlineData("a.GroupBy(x => x % 3).SelectMany(g => g)")]
    [InlineData("a.GroupBy(x => x % 3).SelectMany((g, i) => g)")]
    public void TheLinksAheadOfItAreWalkedAsSystemLinqWalksThem(string source)
    {
        var chains = Asking.Select(terminal => source + ".SelectMany(x => new[] { x, x + 1 })" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "SelectMany");
    }

    [Theory]
    [InlineData("a")]
    [InlineData("l.Where(p)")]
    [InlineData("none")]
    public void EveryTerminalOverTheIndexedFormAnswersAsSystemLinqDoes(string source)
    {
        var chains = Walked.Concat(Asking)
            .Select(terminal => source + ".SelectMany((x, i) => Lazy(x + i))" + terminal);

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals), "SelectMany");
    }

    [Fact]
    public void ANullInnerSequenceFailsAsSystemLinqDoes()
    {
        string[] chains =
        [
            "a.SelectMany(x => (int[])null!).Count()",
            "a.SelectMany(x => (int[])null!).ToList()",
            "a.SelectMany(x => (int[])null!).ToArray()",
            "a.SelectMany(x => (int[])null!).Contains(1)",
            "((int[])null!).SelectMany(x => new[] { x }).ToList()",
            "a.SelectMany((Func<int, IEnumerable<int>>)null!).Count()",
        ];

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains), "SelectMany");
    }

    [Theory]
    [InlineData("a.SelectMany(x => new[] { x }).Append(1).Count()")]
    [InlineData("a.SelectMany(x => new[] { x }).Where(x => x > 1).Concat(a).ToList()")]
    [InlineData("a.SelectMany(x => new[] { x }).Distinct().Contains(1)")]
    [InlineData("a.Append(9).Where((x, i) => true).SelectMany(x => new[] { x }).Count()")]
    [InlineData("a.Concat(a).Select((x, i) => x).SelectMany((x, i) => new[] { x }).ToList().Count")]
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
