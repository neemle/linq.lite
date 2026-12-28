using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LoadProbeTests
{
    private const string Earlier = "cpu  100 0 50 800 50 0 0 0 0 0\ncpu0 1 1 1 1 1 1 1 1 0 0\n";

    [Fact]
    public void TheBusyShareIsWhatIsNeitherIdleNorWaitingBetweenTwoReadings()
    {
        var earlier = CpuTimes.Parse(Earlier)!.Value;
        var later = CpuTimes.Parse("cpu  130 5 60 840 60 3 2 0 9 9\n")!.Value;

        Assert.Equal(50, later.BusyPercentSince(earlier));
    }

    [Fact]
    public void TwoReadingsWithinOneTickHaveNoShare()
    {
        var reading = CpuTimes.Parse(Earlier)!.Value;

        Assert.Null(reading.BusyPercentSince(reading));
    }

    [Theory]
    [InlineData("")]
    [InlineData("cpu 1 2 3\n")]
    [InlineData("intr 1 2 3 4 5 6 7 8 9\n")]
    public void ATextThatIsNoProcessorLineIsNoReading(string text)
    {
        Assert.Null(CpuTimes.Parse(text));
    }

    [Fact]
    public void TheReportNamesTheLeastTheMeanAndTheMostAndTheCompilerServers()
    {
        Assert.Equal(
            "load: busy 10 min, 40 mean, 90 max percent of 4 processors in 3 samples; compiler servers at once: 1",
            LoadProbe.Report([10, 20, 90], 4, 1));
    }

    [Fact]
    public void AShardWithoutASampleReportsNothing()
    {
        using var probe = new LoadProbe();

        Assert.Null(probe.Finish());
    }
}
