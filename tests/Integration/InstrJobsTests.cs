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
    [InlineData("16", 16)]
    public void APositiveWholeNumberOverridesTheRunner(string text, int expected)
    {
        Assert.Equal(expected, InstrJobs.From(text));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("four")]
    [InlineData(" 2")]
    public void AnOverrideThatIsNotPositiveAndWholeIsRefused(string text)
    {
        Assert.Throws<ToolFailure>(() => InstrJobs.From(text));
    }
}
