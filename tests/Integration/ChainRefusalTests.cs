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
        { "Distinct link", "Console.WriteLine(a.Where(" + P + ").Distinct().Count());" },
        { "Distinct first", "Console.WriteLine(a.Distinct().Where(" + P + ").Count());" },
        { "no terminal", "var q = a.Where(" + P + ").Select(" + F + "); foreach (var v in q) Console.WriteLine(v);" },
        { "query syntax", "Console.WriteLine((from x in a where T.P(x) select T.F(x)).Count());" },
        { "indexed Where", "Console.WriteLine(a.Where((x, i) => T.P(x) && i >= 0).Count());" },
        { "indexed Select", "Console.WriteLine(a.Select((x, i) => T.F(x) + i).Sum());" },
        { "indexed Select in the middle", "Console.WriteLine(a.Where(" + P
            + ").Select((x, i) => T.F(x) + i).Count());" },
        { "Count on the root", "Console.WriteLine(a.Count());" },
        { "Sum on the root", "Console.WriteLine(a.Sum());" },
        { "Count with a predicate on the root", "Console.WriteLine(a.Count(" + P + "));" },
        {
            "FirstOrDefault with a default value after Where",
            "Console.WriteLine(a.Where(" + P + ").FirstOrDefault(-1));"
        },
        { "Sum with a selector", "Console.WriteLine(a.Where(" + P + ").Sum(" + F + "));" },
        { "Sum over long", "Console.WriteLine(a.Select(x => (long)T.F(x)).Sum());" },
        { "Sum over nullable int", "Console.WriteLine(a.Select(x => (int?)T.F(x)).Sum());" },
        { "static call form", "Console.WriteLine(Enumerable.Where(a, " + P + ").Count());" },
        { "static terminal form", "Console.WriteLine(Enumerable.Count(a.Where(" + P + ")));" },
        { "Skip after a Where over a window", "Console.WriteLine(a.Skip(2).Where(" + P + ").Skip(1).Count());" },
        { "Take after a Where over a window over a Select",
            "Console.WriteLine(a.Select(" + F + ").Take(2).Where(" + P + ").Take(1).Sum());" },
        { "Skip after a Where over a skip-take",
            "Console.WriteLine(a.Where(" + P + ").Skip(1).Where(" + P + ").Skip(1).Count());" },
        { "Take between Where and Select", "Console.WriteLine(a.Where(" + P + ").Take(2).Select(" + F + ").Sum());" },
        { "Take after a Where and a Select over a window",
            "Console.WriteLine(string.Join(\",\", a.Skip(1).Where(" + P + ").Select(" + F + ").Take(2).ToArray()));" },
        { "Skip after a nested Where over a window over a list",
            "Console.WriteLine(new List<int>(a).Skip(1).Where(" + P + ").Select(" + F + ").Where(" + P
            + ").Skip(1).Sum());" },
        { "Take over a range", "Console.WriteLine(a.Take(1..3).Count());" },
    };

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
        { "intermediate passed as an argument", "Console.WriteLine(Enumerable.Count(a.Where(" + P + ")));" },
        { "conditional access", "int[]? n = a; Console.WriteLine(n?.Where(" + P + ").Count());" },
        { "conditional access before Select", "int[]? n = a; Console.WriteLine(n?.Where(" + P + ").Select(" + F
            + ").Sum());" },
        { "parenthesized intermediate", "Console.WriteLine((a.Where(" + P + ")).Count());" },
        { "parenthesized intermediate before Select",
            "Console.WriteLine((a.Where(" + P + ").Select(" + F + ")).Sum());" },
        { "parenthesized then reused", "var q = (a.Where(" + P + ")); Console.WriteLine(q.Count() + q.Count());" },
        {
            "one link outside the table refuses the whole chain",
            "Console.WriteLine(a.Where(" + P + ").Select(" + F + ").Distinct().Where(" + Q + ").Count());"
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

    [Theory]
    [InlineData("(int, string)[] t = { (1, \"a\"), (2, \"b\"), (3, \"c\") }; Console.WriteLine(t.Where(e => e.Item1 > "
        + "1).Count());")]
    [InlineData("(int Id, string Name)[] t = { (1, \"a\"), (2, \"b\") }; Console.WriteLine(t.Where(e => e.Id > "
        + "1).Select(e => e.Name.Length).Sum());")]
    [InlineData("int[][,] m = { new int[2, 2], new int[1, 1] }; Console.WriteLine(m.Where(e => e.Length > "
        + "1).Count());")]
    [InlineData("List<(int, int)>[] l = { new() { (1, 2) }, new() }; Console.WriteLine(l.Where(e => e.Count > "
        + "0).Count());")]
    [InlineData("List<(int, string)> t = new() { (1, \"a\"), (2, \"b\") }; Console.WriteLine(t.Where(e => e.Item1 > "
        + "1).Count());")]
    [InlineData("List<int[,]> m = new() { new int[2, 2], new int[1, 1] }; Console.WriteLine(m.Where(e => e.Length > "
        + "1).Count());")]
    public void RootElementThatRenderCannotCarryStaysOnSystemLinqAndNothingIsThrown(string statement)
    {
        var result = Parity.Untouched(ChainPrograms.Wrap(ChainPrograms.Array(1), statement));

        Assert.Null(result.Failure);
        Assert.Empty(result.Error);
    }

    private const string Holder = """

        class Holder(int[] items)
        {
            public int[] Items => items;
        }
        """;
}
