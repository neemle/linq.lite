using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NativeAotRuleTests
{
    [Theory]
    [InlineData("zero")]
    [InlineData("nomore")]
    public void AGatedRowWithOnAboveOffFailsAndNamesTheRow(string mark)
    {
        var failures = NativeAotRule.Failures([InstrManifests.Row("a-row", mark, 50, 51)]).ToList();

        var failure = Assert.Single(failures);
        Assert.Contains("a-row", failure, StringComparison.Ordinal);
        Assert.StartsWith("FAIL", failure, StringComparison.Ordinal);
    }

    [Fact]
    public void AnInformationalRowWithOnAboveOffPasses()
    {
        Assert.Empty(NativeAotRule.Failures([InstrManifests.Row("a-row", "info", 50, 5000)]));
    }

    [Theory]
    [InlineData(50, 50)]
    [InlineData(50, 10)]
    [InlineData(0, 0)]
    public void AGatedRowWithOnEqualToOrBelowOffPasses(long off, long on)
    {
        Assert.Empty(NativeAotRule.Failures([InstrManifests.Row("a-row", "zero", off, on)]));
    }

    [Fact]
    public void OnlyTheRowsThatBreakTheRuleAreReportedAmongMany()
    {
        var rows = new[]
        {
            InstrManifests.Row("good"),
            InstrManifests.Row("bad", "nomore", 1, 2),
            InstrManifests.Row("noted", "info", 1, 2),
        };

        var failure = Assert.Single(NativeAotRule.Failures(rows));

        Assert.Contains("bad", failure, StringComparison.Ordinal);
    }
}
