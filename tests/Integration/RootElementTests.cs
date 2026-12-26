using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RootElementTests
{
    private static readonly string[] Asked =
    [
        "Any()", "First()", "FirstOrDefault()", "Last()", "LastOrDefault()", "Single()", "SingleOrDefault()",
        "ElementAt(0)", "ElementAt(2)", "ElementAt(-1)", "ElementAt(int.MaxValue)", "ElementAtOrDefault(1)",
        "ElementAtOrDefault(int.MinValue)", "ElementAtOrDefault(9)", "Contains(3)", "Contains(5)", "Contains(-7)",
        "Count(x => T.P(x))", "Any(x => T.P(x))", "All(x => T.P(x))", "First(x => T.P(x))",
        "FirstOrDefault(x => T.P(x))", "Last(x => T.P(x))", "LastOrDefault(x => T.P(x))", "Single(x => T.P(x))",
        "SingleOrDefault(x => T.P(x))", "First(x => x > 90)", "Last(x => x > 90)", "Any(x => x > 90)",
        "Last((Func<int, bool>)null!)", "Any((Func<int, bool>)null!)",
    ];

    public static TheoryData<string> Sources =>
    [
        "Enumerable.Range(3, 0)", "Enumerable.Range(3, 1)", "Enumerable.Range(2, 4)", "Enumerable.Repeat(3, 0)",
        "Enumerable.Repeat(3, 1)", "Enumerable.Repeat(3, 4)", "Enumerable.Repeat(4, 3)",
    ];

    [Theory]
    [MemberData(nameof(Sources))]
    public void EveryElementTerminalOfABareRootAnswersAsSystemLinq(string source) => Same(source);

    [Theory]
    [MemberData(nameof(Sources))]
    public void EveryElementTerminalBehindASelectAnswersAsSystemLinq(string source) =>
        Same(source + ".Select(x => T.F(x))");

    [Theory]
    [MemberData(nameof(Sources))]
    public void EveryElementTerminalBehindAWhereAnswersAsSystemLinq(string source) =>
        Same(source + ".Where(x => x > 2)");

    [Theory]
    [InlineData("Enumerable.Range(int.MaxValue - 1, 2)", "int.MaxValue")]
    [InlineData("Enumerable.Range(int.MaxValue - 1, 2)", "int.MinValue")]
    [InlineData("Enumerable.Range(int.MinValue, 2)", "int.MinValue + 1")]
    [InlineData("Enumerable.Range(int.MinValue, 2)", "int.MaxValue")]
    [InlineData("Enumerable.Range(int.MinValue, int.MaxValue)", "-2")]
    [InlineData("Enumerable.Range(int.MinValue, int.MaxValue)", "-1")]
    public void ContainsOfARangeHoldsAtTheEndsOfInt(string source, string value) =>
        Parity.Intercepted(RootPrograms.Running(source + ".Contains(" + value + ")", source + ".Last()"));

    [Fact]
    public void ContainsOfARepeatAsksTheElementOnceAndASelectAsksItsValuesUpToTheHit()
    {
        var run = Parity.Intercepted(RootPrograms.Of("""
            Console.WriteLine(Enumerable.Repeat(new Traced(1), 5).Contains(new Traced(1)));
            Console.WriteLine(Enumerable.Repeat(new Traced(1), 5).Contains(new Traced(2)));
            Console.WriteLine(Enumerable.Repeat(new Traced(1), 0).Contains(new Traced(1)));
            Console.WriteLine(Enumerable.Range(1, 5).Select(x => new Traced(x)).Contains(new Traced(3)));
            Console.WriteLine(Enumerable.Repeat<string?>(null, 5).Contains(null));
            """) + """

            readonly struct Traced(int number) : IEquatable<Traced>
            {
                private readonly int _number = number;

                public bool Equals(Traced other)
                {
                    Console.WriteLine(_number + " asked for " + other._number);
                    return _number == other._number;
                }

                public override bool Equals(object? obj) => throw new InvalidOperationException();

                public override int GetHashCode() => throw new InvalidOperationException();
            }
            """);

        Assert.Equal(5, run.Output.Split("asked for").Length - 1);
        Assert.Contains("1 asked for 2", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void AnyAndAnIndexPastTheEndRunNoSelector()
    {
        var run = Parity.Intercepted(RootPrograms.Running(
            "Enumerable.Range(1, 5).Select(x => T.F(x)).Any()",
            "Enumerable.Range(1, 5).Select(x => T.F(x)).ElementAtOrDefault(5)",
            "Enumerable.Repeat(1, 5).Select(x => T.F(x)).Any()",
            "Enumerable.Repeat(1, 5).Select(x => T.F(x)).ElementAtOrDefault(-1)"));

        Assert.DoesNotContain("f1", run.Output, StringComparison.Ordinal);
    }

    [Fact]
    public void LastWithAPredicateGoesBackwardsOverABareRangeAndForwardsBehindASelect()
    {
        var run = Parity.Intercepted(RootPrograms.Running(
            "Enumerable.Range(1, 4).Last(x => T.P(x))",
            "Enumerable.Range(1, 4).Select(x => x).Last(x => T.P(x))"));

        var asked = run.Output.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith('p'));
        Assert.Equal(["p4", "p3", "p1", "p2", "p3", "p4"], asked);
    }

    private static void Same(string source) =>
        Parity.Intercepted(RootPrograms.Running([.. Asked.Select(asked => source + "." + asked)]));
}
