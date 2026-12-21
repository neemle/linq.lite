using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class JitRuleTests
{
    [Theory]
    [InlineData("zero")]
    [InlineData("nomore")]
    public void AGatedRowThatIsNotListedFailsWhenOnIsAboveOffInJitAndNamesTheRow(string mark)
    {
        var failure = Assert.Single(JitRule.Failures([InstrManifests.JitRow("a-row", mark, 50, 51)]));

        Assert.StartsWith("FAIL", failure, StringComparison.Ordinal);
        Assert.Contains("a-row", failure, StringComparison.Ordinal);
        Assert.Contains("JIT", failure, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(50, 50)]
    [InlineData(50, 10)]
    [InlineData(0, 0)]
    public void AGatedRowWithOnEqualToOrBelowOffInJitPasses(long off, long on)
    {
        Assert.Empty(JitRule.Failures([InstrManifests.JitRow("a-row", "zero", off, on)]));
    }

    [Fact]
    public void AnInfoRowPassesWhateverTheJitFiguresAre()
    {
        Assert.Empty(JitRule.Failures([InstrManifests.JitRow("a-row", "info", 50, 5000)]));
    }

    [Fact]
    public void EveryListedRowPassesWhenOnIsAboveOffAndAnUnlistedRowOfTheSameFiguresFails()
    {
        var listed = JitInformational.All.Select(n => InstrManifests.JitRow(n, "zero", 50, 5000)).ToList();

        Assert.Empty(JitRule.Failures(listed));
        Assert.Single(JitRule.Failures([.. listed, InstrManifests.JitRow("unlisted", "zero", 50, 5000)]));
    }

    [Fact]
    public void WithEveryRowOfExpectedTxtAboveOffInJitExactlyTheUnlistedGatedRowsFail()
    {
        var names = InstrManifests.RealNames();
        var rows = names.Select(n => InstrManifests.JitRow(n, "zero", 50, 51)).ToList();

        var failed = JitRule.Failures(rows).ToList();

        Assert.Equal(names.Count - JitInformational.All.Count, failed.Count);
        foreach (var name in JitInformational.All)
        {
            Assert.DoesNotContain(failed, f => f.Contains(": " + name + " ", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void EveryNameOnTheInformationalListIsAScenarioOfExpectedTxt()
    {
        Assert.Empty(JitInformational.All.Except(InstrManifests.RealNames()));
    }

    [Fact]
    public void WithEveryRowOfExpectedTxtBelowOffInJitNothingIsReported()
    {
        var rows = InstrManifests.RealNames().Select(n => InstrManifests.JitRow(n, "nomore", 300, 200));

        Assert.Empty(JitRule.Failures(rows));
    }
}
