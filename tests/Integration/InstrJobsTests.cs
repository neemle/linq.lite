using System.Globalization;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class InstrJobsTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void WithoutAnOverrideTheNumberOfRunsAtOnceIsTheProcessorCountOfTheRunner(string? text)
    {
        var jobs = InstrJobs.From(text);

        Assert.Equal(Environment.ProcessorCount, jobs);
        Assert.True(jobs >= 1);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    [InlineData("4", 4)]
    public void AWholeNumberFromOneUpToTheBoundOverridesTheRunner(string text, int expected)
    {
        Assert.Equal(expected, InstrJobs.From(text));
    }

    [Fact]
    public void TheBoundIsAFewTimesTheProcessorsAndOneMoreIsRefused()
    {
        var most = Environment.ProcessorCount * 4;

        Assert.Equal(most, InstrJobs.From(most.ToString(CultureInfo.InvariantCulture)));
        Assert.Throws<ToolFailure>(() => InstrJobs.From((most + 1).ToString(CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("four")]
    [InlineData(" 2")]
    public void AnOverrideThatIsNotAPositiveWholeNumberIsRefused(string text)
    {
        Assert.Throws<ToolFailure>(() => InstrJobs.From(text));
    }
}
