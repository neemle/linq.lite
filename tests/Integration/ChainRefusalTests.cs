using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainRefusalTests
{
    private const string P = "x => T.P(x)";

    private const string Q = "x => T.Q(x)";

    private const string F = "x => T.F(x)";

    public static TheoryData<string, string> NotInterceptable => new()
    {
        { "IEnumerable root", "IEnumerable<int> e = a; Console.WriteLine(e.Where(" + P + ").Count());" },
        { "Cast link", "Console.WriteLine(a.Where(" + P + ").Cast<int>().Count());" },
        { "Cast first", "Console.WriteLine(a.Cast<int>().Where(" + P + ").Count());" },
        { "no terminal", "var q = a.Where(" + P + ").Select(" + F + "); foreach (var v in q) Console.WriteLine(v);" },
        { "query syntax", "Console.WriteLine((from x in a where T.P(x) select T.F(x)).Count());" },
        { "Count on the root", "Console.WriteLine(a.Count());" },
        { "Sum on the root", "Console.WriteLine(a.Sum());" },
        { "Count with a predicate on the root", "Console.WriteLine(a.Count(" + P + "));" },
        { "Append after a Take behind an indexed Where",
            "Console.WriteLine(a.Where((x, i) => T.P(x) && i >= 0).Select(" + F + ").Take(1).Append(2).Sum());" },
    };

    [Theory]
    [InlineData("a.Select((x, i) => T.F(x) + i).Select(x => T.F(x)).Append(1).Sum()")]
    [InlineData("a.Select((x, i) => T.F(x) + i).Append(1).Skip(1).Sum()")]
    public void ChainTheTableTakesAroundAnIndexFormIsInterceptedAndAnswersAsSystemLinq(string chain)
    {
        var statement = "Console.WriteLine(" + chain + ");";

        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(5), statement));

        Assert.Null(result.Failure);
        Assert.Equal(Parity.Links(chain), Parity.InterceptorCount(result));
    }

    public static TheoryData<string, string> NotWholeChains => new()
    {
        { "stored in a variable and ended later", "var q = a.Where(" + P + "); Console.WriteLine(q.Count());" },
        { "stored in a variable and ended twice",
            "var q = a.Where(" + P + ").Select(" + F + "); Console.WriteLine(q.Sum()); Console.WriteLine(q.Sum());" },
        { "deferred and never terminated", "var q = a.Where(" + P + ").Select(" + F
            + "); Console.WriteLine(\"deferred\");" },
        { "variable then a terminal", "var q = a.Where(" + P + "); var n = q.Count(); Console.WriteLine(n);" },
        { "intermediate passed to a method", "Console.WriteLine(H.Keep(a.Where(" + P + ")).Count());" },
        { "intermediate passed to a method before a Select",
            "Console.WriteLine(H.Keep(a.Where(" + P + ")).Select(" + F + ").Sum());" },
        { "parenthesized conditional access",
            "int[]? n = a; Console.WriteLine((n?.Where(" + P + "))!.Count());" },
        { "parenthesized intermediate", "Console.WriteLine((a.Where(" + P + ")).Count());" },
        { "parenthesized intermediate before Select",
            "Console.WriteLine((a.Where(" + P + ").Select(" + F + ")).Sum());" },
        { "parenthesized then reused", "var q = (a.Where(" + P + ")); Console.WriteLine(q.Count() + q.Count());" },
        {
            "one link outside the table refuses the whole chain",
            "Console.WriteLine(a.Where(" + P + ").Select(" + F + ").Cast<int>().Where(" + Q + ").Count());"
        },
    };

    [Theory]
    [MemberData(nameof(NotInterceptable))]
    public void ChainThatIsNotInterceptableStaysOnSystemLinqSilently(string name, string statement)
    {
        Assert.NotEmpty(name);
        var result = Parity.Untouched(ChainPrograms.Wrap(ChainPrograms.Array(5), statement + Holder));

        Assert.Null(result.Failure);
    }

    [Theory]
    [MemberData(nameof(NotWholeChains))]
    public void ChainThatIsNotAWholeOneExpressionChainStaysOnSystemLinqSilently(string name, string statement)
    {
        Assert.NotEmpty(name);
        var result = Parity.Untouched(ChainPrograms.Wrap(ChainPrograms.Array(5), statement + Holder));

        Assert.Null(result.Failure);
    }

    [Fact]
    public void ChainOverAPropertyThatReturnsAnArrayIsInterceptedBecauseTheRootMayBeAnyExpression()
    {
        var result = Parity.Intercepted(ChainPrograms.Wrap(ChainPrograms.Array(5),
            "Console.WriteLine(new Holder(a).Items.Where(" + P + ").Count());" + Holder));

        Assert.Equal(2, Parity.InterceptorCount(result));
    }

    private const string Holder = """

        class Holder(int[] items)
        {
            public int[] Items => items;
        }
        """;
}
