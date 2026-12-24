using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ContinuedTerminalIdentityTests
{
    public static TheoryData<string, string> Roots => new()
    {
        { "int[]", "new int[] { }|new[] { 1, 2, 3 }" },
        { "List<int>", "new List<int>()|new List<int> { 1, 2, 3 }" },
    };

    [Theory]
    [MemberData(nameof(Roots))]
    public void ThrowingTerminalSkipsTheContinuationAndItsArgumentsAndTheSiteStaysUsable(string type, string values)
    {
        var (empty, full) = Split(values);
        var source = ContinuedTerminalIdentityPrograms.ThrowingTerminal(type, empty, full);

        var result = ContinuedTerminalRun.Intercepted(source, "Where.First", "Where.Last");

        var thrown = result.Output.Split("again")[0];
        Assert.Contains("System.InvalidOperationException", thrown, StringComparison.Ordinal);
        Assert.DoesNotContain("arg", thrown, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Item[]", "new Item[] { null }", "new[] { new Item() }")]
    [InlineData("List<Item>", "new List<Item> { null }", "new List<Item> { new() }")]
    public void ThrowingContinuationFailsAsWithoutTheGeneratorAndTheSiteStaysUsable(
        string type,
        string broken,
        string good)
    {
        var source = ContinuedTerminalIdentityPrograms.ThrowingContinuation(type, broken, good);
        var run = Harness.Report(source);

        var result = Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        Assert.Contains("System.NullReferenceException", result.Output, StringComparison.Ordinal);
        ReportAgreementTests.AssertAgreement(source, run);
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void ContinuationArgumentIsEvaluatedAfterEveryLambdaCall(string type, string values)
    {
        var (_, full) = Split(values);
        var source = ContinuedTerminalIdentityPrograms.ArgumentOrder(type, full);

        ContinuedTerminalRun.Intercepted(source, "Where.Sum");
    }

    [Theory]
    [InlineData("Counter[]", "new Counter[] { new() { N = 5 }, new() { N = 8 } }", false)]
    [InlineData("List<Counter>", "new List<Counter> { new() { N = 5 }, new() { N = 8 } }", false)]
    [InlineData("T[]", "new Counter[] { new() { N = 5 }, new() { N = 8 } }", true)]
    [InlineData("List<T>", "new List<Counter> { new() { N = 5 }, new() { N = 8 } }", true)]
    public void MethodThatMutatesAStructResultWorksOnACopy(string type, string values, bool generic)
    {
        var source = ContinuedTerminalIdentityPrograms.Structs(type, values, generic);

        ContinuedTerminalRun.Intercepted(
            source, "Where.First", "Where.Last", "Where.FirstOrDefault", "Where.LastOrDefault", "Where.ToList");
    }

    [Theory]
    [InlineData("int[]", "new[] { 1, 2, 3, 4, 5 }", false)]
    [InlineData("List<int>", "new List<int> { 1, 2, 3, 4, 5 }", false)]
    [InlineData("T[]", "new[] { 1, 2, 3, 4, 5 }", true)]
    [InlineData("List<T>", "new List<int> { 1, 2, 3, 4, 5 }", true)]
    public void ContinuationArgumentMayRunTheSameSiteAgain(string type, string values, bool generic)
    {
        var source = ContinuedTerminalIdentityPrograms.Recursion(type, values, generic);

        ContinuedTerminalRun.Intercepted(source, "Where.Count", "Where.First", "Where.ToList");
    }

    [Theory]
    [InlineData("List<int>", false)]
    [InlineData("List<T>", true)]
    public void LambdaThatChangesTheListFailsOrAnswersAsWithoutTheGenerator(string type, bool generic)
    {
        var source = ContinuedTerminalIdentityPrograms.ChangedList(type, generic);
        var run = Harness.Report(source);

        var result = Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        Assert.Contains("System.InvalidOperationException", result.Output, StringComparison.Ordinal);
        ReportAgreementTests.AssertAgreement(source, run);
    }

    [Fact]
    public void RefReturningMemberOfAResultRefersToWhatItRefersToWithoutTheGenerator()
    {
        var source = ContinuedTerminalIdentityPrograms.RefReturns;
        var run = Harness.Report(source);

        var result = Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        Assert.Null(result.Failure);
        ReportAgreementTests.AssertAgreement(source, run);
    }

    [Fact]
    public void SpanAndRefStructUsesOfAResultAnswerAsWithoutTheGenerator()
    {
        var source = ContinuedTerminalIdentityPrograms.Spans;
        var run = Harness.Report(source);

        var result = Parity.AssertIntercepted(Harness.Classic(source), run.Result);

        Assert.Null(result.Failure);
        ReportAgreementTests.AssertAgreement(source, run);
    }

    [Fact]
    public void TerminalInsideTheLambdaOfAnotherContinuedChainAnswersAsWithoutTheGenerator()
    {
        var source = ContinuedTerminalIdentityPrograms.Nested;

        ContinuedTerminalRun.Intercepted(source, "Where.Select.Sum", "Where.Count", "Where.ToList");
    }

    [Fact]
    public void AwaitInAContinuationAnswersAsWithoutTheGenerator()
    {
        var source = ContinuedTerminalIdentityPrograms.Awaits;

        ContinuedTerminalRun.Intercepted(source, "Where.Sum", "Where.First", "Where.ToList", "Where.Last");
    }

    [Fact]
    public void DynamicContinuationArgumentAnswersAsWithoutTheGenerator()
    {
        var source = ContinuedTerminalIdentityPrograms.Dynamics;

        ContinuedTerminalRun.Intercepted(source, "Where.Count", "Where.First", "Where.ToList");
    }

    [Fact]
    public void ForgivingOrConditionalOperatorsAroundAContinuedChainStayIntercepted()
    {
        var source = ContinuedTerminalIdentityPrograms.Forgiving;

        ContinuedTerminalRun.Intercepted(source, "Where.Count", "Where.FirstOrDefault", "Where.ToList");
    }

    private static (string Empty, string Full) Split(string values)
    {
        var parts = values.Split('|');
        return (parts[0], parts[1]);
    }
}
