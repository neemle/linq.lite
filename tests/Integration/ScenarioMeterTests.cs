using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ScenarioMeterTests
{
    [Fact]
    public void FourIdenticalResultLinesGiveTheGateMarkOfTheLine()
    {
        var line = "where-select-count nomore 123";

        Assert.Equal("nomore", ScenarioMeter.MarkOf("where-select-count", [line, line, line, line]));
    }

    [Fact]
    public void ResultLinesThatDifferAreRefused()
    {
        string[] lines = ["a zero 1", "a zero 1", "a zero 2", "a zero 1"];

        Assert.Throws<ToolFailure>(() => ScenarioMeter.MarkOf("a", lines));
    }

    [Fact]
    public void NoResultLineIsRefused()
    {
        Assert.Throws<ToolFailure>(() => ScenarioMeter.MarkOf("a", []));
    }

    [Theory]
    [InlineData("b zero 1")]
    [InlineData("a")]
    public void ALineOfAnotherScenarioOrWithoutAMarkIsRefused(string line)
    {
        Assert.Throws<ToolFailure>(() => ScenarioMeter.MarkOf("a", [line, line]));
    }
}
