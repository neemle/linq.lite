using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RunnerStepCommandsTests
{
    private const long Gigabyte = 1L << 30;

    [Fact]
    public void SixteenGigabytesRoundedUpGetTheSwapFile()
    {
        var (asked, output) = Swap((15 * Gigabyte) + 1);

        Assert.Equal(
            [
                "sudo fallocate -l 8G /swap-tests", "sudo chmod 600 /swap-tests", "sudo mkswap /swap-tests",
                "sudo swapon /swap-tests", "free -h",
            ],
            asked);
        Assert.Equal("free disk on /: 16 GB" + Environment.NewLine, output);
    }

    [Fact]
    public void LessDiskLeavesTheSwapFileOutWithAWarning()
    {
        var (asked, output) = Swap(15 * Gigabyte);

        Assert.Equal(["free -h"], asked);
        Assert.Contains("::warning::15 GB free on /, the 8 GB swap file is left out", output, StringComparison.Ordinal);
    }

    [Fact]
    public void AFailedStepOfTheSwapFileFails()
    {
        var command = new AddSwapCommand(_ => new ProcessResult(1, "", ""), () => 20 * Gigabyte, TextWriter.Null);

        var failure = Assert.Throws<ToolFailure>(() => command.Run([]));

        Assert.Equal("sudo fallocate -l 8G /swap-tests failed with exit code 1", failure.Message);
        Assert.Throws<ToolUsage>(() => command.Run(["8G"]));
    }

    [Fact]
    public void ValgrindIsInstalledAtTheGivenVersionAndTheHostIsPrinted()
    {
        var asked = new List<string>();

        var code = new InstallValgrindCommand(call => Ran(asked, call)).Run(["1:3.26.0-0ubuntu1"]);

        Assert.Equal(0, code);
        Assert.Equal(
            [
                "sudo apt-get update", "sudo apt-get install -y valgrind=1:3.26.0-0ubuntu1", "valgrind --version",
                "lscpu",
            ],
            asked);
    }

    [Theory]
    [InlineData()]
    [InlineData("")]
    [InlineData("-o")]
    [InlineData("1 2")]
    [InlineData("1", "2")]
    public void AnInstallWithoutOneVersionIsAUsageError(params string[] args)
    {
        var command = new InstallValgrindCommand(_ => throw new InvalidOperationException("ran"));

        Assert.Throws<ToolUsage>(() => command.Run(args));
    }

    [Fact]
    public void AFailedInstallStops()
    {
        var command = new InstallValgrindCommand(_ => new ProcessResult(100, "", ""));

        var failure = Assert.Throws<ToolFailure>(() => command.Run(["1.0"]));

        Assert.Equal("sudo apt-get update failed with exit code 100", failure.Message);
    }

    [Fact]
    public void TheGoalVerdictGoesToTheOutputAndTheStepSummary()
    {
        var summary = Path.Join(Directory.CreateTempSubdirectory("verdict").FullName, "summary.md");
        using var output = new StringWriter();
        var context = new ToolContext(output, name => name == "GITHUB_STEP_SUMMARY" ? summary : null);

        var code = new GoalVerdictCommand(context).Run(["10.0.x"]);

        const string Text = "Goal verdict 10.0.x, generator on versus off, passed in JIT and in NativeAOT, on "
            + "x86-64 and ARM64, on allocation (measure) and on instructions (instr), except the instruction "
            + "comparisons excused below.\n";
        var printed = output.ToString();
        Assert.Equal((0, printed), (code, File.ReadAllText(summary)));
        Assert.StartsWith(Text, printed, StringComparison.Ordinal);
        Assert.Throws<ToolUsage>(() => new GoalVerdictCommand(context).Run([]));
    }

    [Fact]
    public void TheGoalVerdictSaysWhichInstructionComparisonsItExcused()
    {
        string[] platforms = ["JIT x86-64", "JIT ARM64", "NativeAOT x86-64", "NativeAOT ARM64"];
        using var output = new StringWriter();

        new GoalVerdictCommand(new ToolContext(output, _ => null)).Run(["10.0.x"]);

        var printed = output.ToString();
        Assert.All(InstrWarnings.Names, name =>
        {
            var excused = platforms.Where(platform => InstrWarnings.Excuses(name, platform));
            Assert.Contains($"{name} ({string.Join(", ", excused)})", printed, StringComparison.Ordinal);
        });
        Assert.Contains(InstrWarnings.Reason, printed, StringComparison.Ordinal);
        Assert.Contains("compact System.Linq pair (demo-compact)", printed, StringComparison.Ordinal);
        Assert.Contains(JitInformational.Reason, printed, StringComparison.Ordinal);
        Assert.DoesNotContain("generic-repeat-tolist", printed, StringComparison.Ordinal);
    }

    [Fact]
    public void AGateWhoseLegsAllSucceededPasses()
    {
        var gate = Gate("""{"measure-leg":{"result":"success"},"channels":{"result":"success"}}""");

        Assert.Equal(0, gate.Run([]));
        Assert.Throws<ToolUsage>(() => gate.Run(["measure-leg"]));
    }

    [Theory]
    [InlineData("""{"measure-leg":{"result":"failure"}}""", "not every needed job succeeded: measure-leg: failure")]
    [InlineData("""{"measure-leg":{"result":"skipped"}}""", "not every needed job succeeded: measure-leg: skipped")]
    [InlineData("""{"measure-leg":{"result":"cancelled"}}""", "not every needed job succeeded: measure-leg: cancelled")]
    [InlineData("{}", "the needs results name no job")]
    [InlineData(null, "the needs results are not set")]
    public void AGateWithALegThatDidNotSucceedFails(string? needs, string problem)
    {
        var failure = Assert.Throws<ToolFailure>(() => Gate(needs).Run([]));

        Assert.Equal(problem, failure.Message);
    }

    [Fact]
    public void TheInstructionGateWritesItsHeadingBeforeItChecksTheLegs()
    {
        using var output = new StringWriter();
        var gate = new InstrGateCommand(new ToolContext(output, _ => null));

        Assert.Throws<ToolFailure>(() => gate.Run(["10.0.x", "legs", "ARM64"]));

        Assert.Equal("## ARM64\n", output.ToString());
    }

    private static NeedsGateCommand Gate(string? needs)
    {
        return new NeedsGateCommand(new ToolContext(TextWriter.Null, name => name == "NEEDS" ? needs : null));
    }

    private static (List<string> Asked, string Output) Swap(long free)
    {
        var asked = new List<string>();
        using var output = new StringWriter();
        var code = new AddSwapCommand(call => Ran(asked, call), () => free, output).Run([]);
        Assert.Equal(0, code);
        return (asked, output.ToString());
    }

    private static ProcessResult Ran(List<string> asked, ProcessCall call)
    {
        asked.Add(string.Join(' ', call.Arguments.Prepend(call.File)));
        return new ProcessResult(0, "", "");
    }
}
