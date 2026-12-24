using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TimeVerdictTests
{
    private const int Screen = TimeVerdict.ScreenRounds;

    private const int Confirm = TimeVerdict.ConfirmRounds;

    [Theory]
    [InlineData(100, 110, 0)]
    [InlineData(100, 111, 1)]
    [InlineData(100, 89, -1)]
    [InlineData(4, 5, 0)]
    [InlineData(4, 5.5, 1)]
    public void ARoundIsBeyondTheMarginOnlyOverATenthAndOverOneNanosecond(double off, double on, int position)
    {
        Assert.Equal(position, TimeVerdict.Position(off, on));
    }

    [Fact]
    public void TwelveRoundsAboveAskForMoreRoundsAndAreNotYetAVerdict()
    {
        var (off, on) = Rounds(Screen, 0);

        Assert.True(TimeVerdict.Open(off, on));
        Assert.Equal(TimeOutcome.NotSeparated, TimeVerdict.Judge(off, on));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void TwentySixRoundsWithAtMostTwoNotAboveAreSlower(int misses)
    {
        var (off, on) = Rounds(Confirm - misses, misses);

        Assert.Equal(TimeOutcome.Slower, TimeVerdict.Judge(off, on));
        Assert.False(TimeVerdict.Open(off, on));
    }

    [Fact]
    public void AThirdRoundNotAboveEndsTheConfirmationWithoutAVerdict()
    {
        var (off, on) = Rounds(14, 3);

        Assert.False(TimeVerdict.Open(off, on));
        Assert.Equal(TimeOutcome.NotSeparated, TimeVerdict.Judge(off, on));
    }

    [Theory]
    [InlineData(100, "within the margin")]
    [InlineData(50, "faster")]
    [InlineData(200, "not separated")]
    public void TheFirstTwelveRoundsSayWithinFasterOrNeither(double on, string verdict)
    {
        var off = Enumerable.Repeat(100.0, Screen).ToList();
        var other = Enumerable.Repeat(on, Screen).ToList();

        Assert.Equal(verdict, TimeSummary.Word(TimeVerdict.Judge(off, other)));
    }

    [Fact]
    public void RoundsOnBothSidesOfTheMarginAreNotSeparatedAndGetNoMoreRounds()
    {
        var off = Enumerable.Repeat(100.0, Screen).ToList();
        var on = Enumerable.Range(0, Screen).Select(round => round % 2 == 0 ? 100.0 : 150.0).ToList();

        Assert.False(TimeVerdict.Open(off, on));
        Assert.Equal(TimeOutcome.NotSeparated, TimeVerdict.Judge(off, on));
    }

    [Fact]
    public void FewerThanTwelveRoundsSeparateNothing()
    {
        var (off, on) = Rounds(Screen - 1, 0);

        Assert.Equal(TimeOutcome.NotSeparated, TimeVerdict.Judge(off, on));
    }

    [Fact]
    public void EveryScenarioSeesAllSixOrdersInSixShuffledRounds()
    {
        var samples = Enumerable.Range(0, 710).Select(i => $"scenario-{i}").Select(TimeSamples.Empty).ToList();
        var seen = samples.ToDictionary(s => s.Name, _ => new List<string>());

        for (var round = 0; round < 6; round++)
        {
            foreach (var scenario in TimeRounds.Shuffle(samples, round))
            {
                seen[scenario.Name].Add(string.Concat(TimeRounds.Order(scenario, round)));
            }
        }

        Assert.All(seen.Values,
            orders => Assert.Equal(["012", "021", "102", "120", "201", "210"], orders.Order()));
    }

    [Fact]
    public void TheSummaryNamesTheFindingAndSaysTheControlHeld()
    {
        var text = TimeSummary.Build("jit-x", "cpu", [Row("slow-one", 200, 100), Row("same-one", 100, 100)]);

        Assert.Contains("**Findings, generated code slower beyond the margin: 1**", text, StringComparison.Ordinal);
        Assert.Contains("| slow-one | 100.0 | 200.0 | 2.000 | 100.0 | 26/26 | slower |", text,
            StringComparison.Ordinal);
        Assert.Contains("| slower | 1 | 0 |", text, StringComparison.Ordinal);
        Assert.Contains("no scenario of the off binary was judged different", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSummarySaysTheMarginDoesNotHoldWhenTheOffBinaryDiffersFromItself()
    {
        var text = TimeSummary.Build("jit-x", "cpu", [Row("noisy-one", 100, 200)]);

        Assert.Contains("the margin does NOT hold on this run, off differs from off in: noisy-one.", text,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("other 3")]
    [InlineData("name")]
    [InlineData("name 0")]
    public void AnAnswerThatIsNoSampleOfTheScenarioFails(string? line)
    {
        var failure = Assert.Throws<ToolFailure>(() => TimeWorker.Parse("name", line));

        Assert.StartsWith("name: no sample", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADllRunsOnTheDotnetHostUntieredAndABinaryRunsAsItIs()
    {
        var jit = TimeCompareCommand.Binary("on", "/x/Demo.dll");
        var aot = TimeCompareCommand.Binary("on", "/x/Demo");

        Assert.Equal(["dotnet", "/x/Demo.dll"], jit.Command);
        Assert.Equal("0", jit.Variables!["DOTNET_TieredCompilation"]);
        Assert.Equal(["/x/Demo"], aot.Command);
        Assert.Null(aot.Variables);
    }

    private static TimeRow Row(string name, double on, double control)
    {
        var off = Enumerable.Repeat(100.0, Confirm).ToList();
        return TimeRow.Of(new TimeSamples(
            name,
            0,
            off,
            Enumerable.Repeat(on, Confirm).ToList(),
            Enumerable.Repeat(control, Confirm).ToList()));
    }

    private static (List<double> Off, List<double> On) Rounds(int above, int within)
    {
        var off = Enumerable.Repeat(100.0, above + within).ToList();
        var on = Enumerable.Repeat(150.0, above).Concat(Enumerable.Repeat(100.0, within)).ToList();
        return (off, on);
    }
}
