using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OraclePackFailureTests : IDisposable
{
    private readonly OraclePackWork work = new();

    [Fact]
    public void AMissingOutputIsRefusedByName()
    {
        work.Prepared("on");
        File.Delete(Path.Join(work.Work, "on", "output.txt"));

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "output.txt is missing");
    }

    [Fact]
    public void AnEmptyOutputIsRefusedByName()
    {
        work.Prepared("on");
        File.WriteAllText(Path.Join(work.Work, "on", "output.txt"), "");

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "output.txt is empty");
    }

    [Fact]
    public void AMissingReportOfTheJitBuildIsRefusedByName()
    {
        work.Prepared("on");
        File.Delete(Path.Join(work.Work, "on", "report.sarif"));

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "report.sarif is missing");
    }

    [Fact]
    public void ALegWhoseImageTheAllocationGateDidNotReadIsRefusedByName()
    {
        work.Prepared("on");
        File.Delete(Path.Join(work.Work, OracleArtifacts.Alloc));

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "alloc-gate.json is missing");
    }

    [Fact]
    public void AGeneratorOutputWithoutTheLineOfCountsIsRefused()
    {
        work.Prepared("on");
        File.WriteAllText(Path.Join(work.Work, "gen.txt"), "coverage: 1 branches\n7 11 five 2 9\n");

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "does not end with the line of five counts");
    }

    [Fact]
    public void ALegWithoutTheLogOfItsBuildIsRefused()
    {
        work.Prepared("on", withLog: false);

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-aot", "on"));

        GateAssert.Names(failure.Message, "aot.log is missing");
    }

    [Theory]
    [InlineData("")]
    [InlineData("10.0.x on: the build printed no facts\n")]
    [InlineData("10.0.x off: sdk=10.0.405 IL2xxx_IL3xxx_warnings=0\n")]
    public void ALogWithoutTheInfoLineOfTheModeOfTheLegIsRefused(string log)
    {
        work.Prepared("on");
        File.WriteAllText(Path.Join(work.Work, "aot.log"), "docker output\n" + log);

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-aot", "on"));

        GateAssert.Names(failure.Message, "aot.log holds 0 info lines of mode on, expected one");
    }

    [Fact]
    public void ALogWithTwoInfoLinesOfTheModeOfTheLegIsRefused()
    {
        work.Prepared("on");
        File.WriteAllText(Path.Join(work.Work, "aot.log"), work.InfoLine("on") + "\n" + work.InfoLine("on") + "\n");

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-aot", "on"));

        GateAssert.Names(failure.Message, "aot.log holds 2 info lines of mode on, expected one");
    }

    [Theory]
    [InlineData("", "switch.txt holds 0 switch lines, expected one")]
    [InlineData("System.Linq.Enumerable.IsSizeOptimized=1\n", "switch.txt holds 0 switch lines, expected one")]
    [InlineData(null, "switch.txt is missing")]
    public void ARunThatDidNotPrintItsSwitchOnceIsRefused(string? seen, string cause)
    {
        work.Prepared("on");
        var path = Path.Join(work.Work, "on", "switch.txt");
        File.Delete(path);
        if (seen is not null)
        {
            File.WriteAllText(path, seen);
        }

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-aot", "on"));

        GateAssert.Names(failure.Message, cause);
    }

    [Fact]
    public void TheCompactLegIsPackedWithTheSwitchItsRunPrinted()
    {
        work.Prepared("on");
        var path = Path.Join(work.Work, "on", "switch.txt");
        File.WriteAllText(path, "a warning\nSystem.Linq.Enumerable.IsSizeOptimized=True\n");

        var manifest = work.Pack("oracle-aot-compact", "on");

        Assert.True(manifest.Identity.Slot == "oracle-aot-compact/on", "the slot");
        Assert.True(manifest.Facts["size_optimized"] == "True", "the switch fact");
        Assert.True(manifest.Facts["il_warnings"] == "0", "the il_warnings fact");
    }

    [Fact]
    public void TheJitBuildIsPackedOnlyForTheOnMode()
    {
        work.Prepared("off");

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "off"));

        GateAssert.Names(failure.Message, "oracle-jit is packed for mode on only");
    }

    [Theory]
    [InlineData("oracle", "on", "unknown kind oracle")]
    [InlineData("oracle-aot", "both", "unknown mode both")]
    public void AnUnknownKindOrModeIsRefused(string kind, string mode, string cause)
    {
        work.Prepared("on");

        var failure = Assert.Throws<ToolFailure>(() => work.Pack(kind, mode));

        GateAssert.Names(failure.Message, cause);
    }

    [Fact]
    public void AnEmptyChannelIsRefused()
    {
        work.Prepared("on");
        var identity = new ArtifactIdentity("oracle-jit", " ", "on", "3333");

        var out1 = work.Out();

        var failure = Assert.Throws<ToolFailure>(() => OraclePacker.Pack(identity, work.Work, out1, work.ProgramPath));

        GateAssert.Names(failure.Message, "the channel and the commit must not be empty");
    }

    [Fact]
    public void AnOutputFolderThatIsNotEmptyIsRefusedAndKeepsItsFile()
    {
        work.Prepared("on");
        Directory.CreateDirectory(work.Out());
        File.WriteAllText(Path.Join(work.Out(), "stale.txt"), "x");

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "exists and is not empty");
        Assert.True(File.Exists(Path.Join(work.Out(), "stale.txt")));
    }

    [Fact]
    public void AGeneratedFileThatCannotBeReadIsRefusedByName()
    {
        work.Prepared("on");
        File.CreateSymbolicLink(Path.Join(work.Work, "on", "gen", "dangling.g.cs"), Path.Join(work.Root, "nowhere"));

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "the generated tree cannot be read");
    }

    [Fact]
    public void AMissingOracleProgramIsRefused()
    {
        work.Prepared("on");
        File.Delete(work.ProgramPath);

        var failure = Assert.Throws<ToolFailure>(() => work.Pack("oracle-jit", "on"));

        GateAssert.Names(failure.Message, "the oracle program is missing");
    }

    public void Dispose()
    {
        work.Dispose();
    }
}
