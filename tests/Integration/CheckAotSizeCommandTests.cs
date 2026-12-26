using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CheckAotSizeCommandTests
{
    private const string Off = "10.0 off: sdk=10.0.405 rid=linux-musl-x64 generated=0 bytes=1000000 PT_INTERP=0";
    private const string On = "10.0 on: sdk=10.0.405 rid=linux-musl-x64 generated=9 bytes=1012345 PT_INTERP=0";

    [Fact]
    public void BothSizesAndTheRatioGoToTheOutputAndTheStepSummary()
    {
        var (code, output, summary) = Run("10.0.x", "noise bytes=1", Off, On);

        const string Table = "### 10.0: static NativeAOT binary size in bytes (size-optimised, musl)\n\n"
            + "| generator off | generator on | on/off |\n|---|---|---|\n| 1000000 | 1012345 | 1.0123 |\n";
        Assert.Equal((0, Table, Table), (code, output, summary));
    }

    [Theory]
    [InlineData(Off)]
    [InlineData(On)]
    [InlineData(Off, On, On)]
    [InlineData(Off, "10.0 on: sdk=10.0.405 bytes=x1")]
    [InlineData(Off, "10.0 on: sdk=10.0.405 bytes=")]
    [InlineData(Off, "10.0 on: sdk=10.0.405")]
    public void ALogWithoutExactlyOneNumberForEachModeFails(params string[] lines)
    {
        var failure = Assert.Throws<ToolFailure>(() => Run("10.0.x", lines));

        Assert.Contains("no single bytes= value in ", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOffSizeOfZeroFailsBecauseThereIsNoRatio()
    {
        var failure = Assert.Throws<ToolFailure>(() => Run("10.0.x", "10.0 off: bytes=0", "10.0 on: bytes=5"));

        Assert.Contains("off: bytes=0", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AMissingArgumentIsAUsageErrorAndAMissingLogFails()
    {
        using var error = new StringWriter();

        Assert.Equal(2, new CheckAotSizeCommand(error: error).Run(["10.0.x"]));
        Assert.Contains("usage: check-aot-size <channel> <log>", error.ToString(), StringComparison.Ordinal);
        Assert.Throws<ToolFailure>(() => new CheckAotSizeCommand().Run(["10.0.x", "absent.log"]));
    }

    private static (int Code, string Output, string Summary) Run(string channel, params string[] lines)
    {
        var root = Directory.CreateTempSubdirectory("aot-size").FullName;
        var log = Path.Join(root, "demo-aot.log");
        var summary = Path.Join(root, "summary.md");
        File.WriteAllLines(log, lines);
        using var output = new StringWriter();
        var context = new ToolContext(output, name => name == "GITHUB_STEP_SUMMARY" ? summary : null);
        var code = new CheckAotSizeCommand(context).Run([channel, log]);
        return (code, output.ToString(), File.ReadAllText(summary));
    }
}
