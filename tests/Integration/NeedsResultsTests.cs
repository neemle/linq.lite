using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NeedsResultsTests
{
    [Fact]
    public void EveryNeededJobThatSucceededLeavesNothingToReport()
    {
        const string json = """{"instr-leg":{"result":"success","outputs":{}},"channels":{"result":"success"}}""";

        Assert.Empty(NeedsResults.NotSuccessful(json));
    }

    [Theory]
    [InlineData("failure")]
    [InlineData("cancelled")]
    [InlineData("skipped")]
    public void AJobWithAnyOtherResultIsReportedByName(string result)
    {
        var json = $$$"""{"instr-leg":{"result":"{{{result}}}"},"channels":{"result":"success"}}""";

        var failed = NeedsResults.NotSuccessful(json);

        Assert.Equal([$"instr-leg: {result}"], failed);
    }

    [Theory]
    [InlineData("""{"instr-leg":{}}""")]
    [InlineData("""{"instr-leg":{"result":3}}""")]
    [InlineData("""{"instr-leg":"success"}""")]
    public void AJobWithoutAStringResultIsReported(string json)
    {
        Assert.Single(NeedsResults.NotSuccessful(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("{}")]
    [InlineData("[]")]
    public void MissingOrEmptyNeedsRefuseInsteadOfPassing(string? json)
    {
        Assert.Throws<ToolFailure>(() => NeedsResults.NotSuccessful(json));
    }
}
