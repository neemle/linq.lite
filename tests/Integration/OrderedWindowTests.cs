using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OrderedWindowTests
{
    // The counts are values of the run, and the logging key shows what the partial sort and the selection compare.
    private const string Locals = """
        int below = -1, zero = 0, one = 1, two = 2, six = 6, seven = 7, eight = 8, most = int.MaxValue;
        Func<int, int> k = x => { Console.Write("k" + x + " "); return x % 3; };
        Func<int, Weight> w = x => { Console.Write("w" + x + " "); return new Weight(x * 7 % 11); };
        int[] many = new int[40];
        for (var at = 0; at < many.Length; at++) many[at] = at * 37 % 41;
        _ = (below, zero, one, two, six, seven, eight, most);

        """;

    private const string Types = """

        readonly struct Weight(int value) : IComparable<Weight>
        {
            public int CompareTo(Weight other)
            {
                Console.Write("c" + value + "," + other.Value + " ");
                return (value / 2).CompareTo(other.Value / 2);
            }

            public int Value => value;
        }

        """;

    private static readonly string[] Windows =
    [
        ".Skip(below)", ".Skip(zero)", ".Skip(one)", ".Skip(six)", ".Skip(seven)", ".Skip(most)", ".Take(below)",
        ".Take(zero)", ".Take(one)", ".Take(two)", ".Take(eight)", ".Take(most)", ".Skip(one).Take(one)",
        ".Skip(two).Take(six)", ".Take(six).Skip(two)", ".Skip(one).Skip(most)", ".Take(zero).Skip(one)",
        ".Skip(one).Skip(two)", ".Take(six).Take(two)",
    ];

    private static readonly string[] Terminals =
    [
        ".Count()", ".Any()", ".First()", ".FirstOrDefault()", ".Last()", ".LastOrDefault()", ".ElementAt(0)",
        ".ElementAt(1)", ".ElementAt(-1)", ".ElementAtOrDefault(20)", ".ToList()", ".ToArray()",
    ];

    private static readonly string[] Others =
    [
        ".Contains(2)", ".Count(q)", ".Any(q)", ".All(q)", ".First(q)", ".Last(q)", ".Select(f).ToList()",
        ".Select(f).ToArray()", ".Select(f).First()", ".Select(f).Last()", ".Select(f).Count()", ".Select(f).Any()",
        ".Where(p).ToList()", ".Where(p).ToArray()", ".Where(p).ElementAt(1)", ".Where(p).Count()",
    ];

    [Theory]
    [InlineData("a.Order()")]
    [InlineData("a.OrderByDescending(k)")]
    [InlineData("l.OrderBy(w)")]
    [InlineData("none.OrderBy(k)")]
    [InlineData("a.Where(p).OrderBy(k)")]
    [InlineData("l.Select(f).OrderByDescending(k)")]
    [InlineData("a.OrderBy(k).ThenByDescending(w)")]
    public void EveryTerminalOfAWindowAnswersAsSystemLinqDoes(string source)
    {
        var chains = Windows.SelectMany(window => Terminals.Select(terminal => source + window + terminal));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Order");
    }

    [Theory]
    [InlineData("many.OrderBy(w)")]
    [InlineData("many.OrderBy(x => x)")]
    [InlineData("a.Where(p).OrderBy(w)")]
    public void TheOtherTerminalsOfAWindowAnswerAsSystemLinqDoes(string source)
    {
        var windows = new[] { ".Skip(one)", ".Take(two)", ".Skip(two).Take(eight)", ".Take(zero)", ".Skip(most)" };
        var chains = windows.SelectMany(window => Others.Concat(Terminals).Select(t => source + window + t));

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Order");
    }

    [Fact]
    public void TheListOfAWindowHasSystemLinqsCapacity()
    {
        var chains = Enumerable.Range(1, 9).SelectMany(size => new[]
        {
            "many.OrderBy(x => x).Take(" + size + ").ToList()",
            "many.OrderByDescending(k).Skip(3).Take(" + size + ").ToList()",
            "many.Order().Take(" + size + ").Select(f).ToList()",
        });

        LaterOperatorPrograms.AssertEveryChainIsInterceptedAndAnswersAsSystemLinq(
            LaterOperatorPrograms.Wrap(chains, Locals) + Types, "Order");
    }

    [Theory]
    [InlineData("a.Order().Take(1..3).ToList()")]
    [InlineData("a.Order().Select(x => x).Skip(1).First()")]
    [InlineData("a.Order().Where(x => x > 1).Take(1).First()")]
    public void AWindowOutsideTheTableStaysOnSystemLinq(string chain)
    {
        var source = LaterOperatorPrograms.Wrap([chain]);

        var chains = ReportReader.Chains(Harness.Report(source).Report)
            .Where(entry => entry.Chain.Contains("Order", StringComparison.Ordinal));

        Assert.DoesNotContain(chains, entry => entry.Outcome == "Intercepted");
        Parity.AssertSame(Harness.Classic(source), Harness.Run(source));
    }
}
