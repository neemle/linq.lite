using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleCommandsTests
{
    [Theory]
    [InlineData("oracle-pack", "usage: oracle-pack")]
    [InlineData("oracle-aot-gate", "usage: oracle-aot-gate")]
    public void BothCommandsAreRegisteredAndRefuseAnArgumentListOfTheWrongSize(string name, string usage)
    {
        using var error = new StringWriter();

        var code = Commands.Run([name], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), usage);
    }

    [Fact]
    public void AnUnknownCommandIsUsageThatListsBothOracleCommands()
    {
        using var error = new StringWriter();

        var code = Commands.Run(["oracle-unknown"], error);

        Assert.Equal(2, code);
        GateAssert.Names(error.ToString(), "oracle-pack");
        GateAssert.Names(error.ToString(), "oracle-aot-gate");
    }

    [Fact]
    public void PackReadsKindModeAndChannelInThatOrderAndTheCommitFromGithubSha()
    {
        using var work = new OraclePackWork().Prepared("off", withTree: false);
        using var output = new StringWriter();
        var command = new OraclePackCommand(work.ProgramPath, Context(output, ("GITHUB_SHA", "4444")));

        var code = command.Run(["oracle-aot", "off", "11.0.x", work.Work, work.Out()]);

        var read = ManifestFiles.ReadAll<ArtifactManifest>(work.Out(), "manifest.json")[0];
        Assert.Equal(0, code);
        Assert.True(read.Identity == new ArtifactIdentity("oracle-aot", "11.0.x", "off", "4444"), "the identity");
        GateAssert.Names(output.ToString(), "oracle-aot/off 11.0.x: 3 files packed");
    }

    [Fact]
    public void PackWithoutGithubShaIsRefusedByName()
    {
        using var work = new OraclePackWork().Prepared("on");
        using var output = new StringWriter();
        var command = new OraclePackCommand(work.ProgramPath, Context(output));

        var failure = Assert.Throws<ToolFailure>(
            () => command.Run(["oracle-jit", "on", "10.0.x", work.Work, work.Out()]));

        GateAssert.Names(failure.Message, "GITHUB_SHA is not set");
    }

    [Fact]
    public void TheChannelOfThePackLogLineCannotInjectACommand()
    {
        using var work = new OraclePackWork().Prepared("off", withTree: false);
        using var output = new StringWriter();
        var command = new OraclePackCommand(work.ProgramPath, Context(output, ("GITHUB_SHA", "4444")));

        command.Run(["oracle-aot", "off", "x\n::add-mask::v", work.Work, work.Out()]);

        var injected = output.ToString().Contains("\n::", StringComparison.Ordinal);
        Assert.False(injected, "an injected line in the pack log");
    }

    [Fact]
    public void TheGateCommandTakesTheChannelFromItsFirstArgumentAndTheCommitAndNeedsFromTheEnvironment()
    {
        using var artifacts = new OracleArtifactFixture();
        using var output = new StringWriter();
        var command = new OracleAotGateCommand(Healthy(output));

        var code = command.Run([OracleArtifactFixture.Channel, artifacts.Root]);
        var other = Assert.Throws<ToolFailure>(() => command.Run(["11.0.x", artifacts.Root]));

        Assert.Equal(0, code);
        GateAssert.Names(output.ToString(), "NativeAOT on identical to JIT on and to NativeAOT off");
        GateAssert.Names(other.Message, "is for channel 10.0.x, this gate is for channel 11.0.x");
    }

    [Fact]
    public void TheGateCommandReadsTheCommitFromGithubShaAndRefusesWhenItIsNotSet()
    {
        using var artifacts = new OracleArtifactFixture();
        using var output = new StringWriter();
        string[] args = [OracleArtifactFixture.Channel, artifacts.Root];
        var needs = ("NEEDS", OracleArtifactFixture.Healthy);
        var other = new OracleAotGateCommand(Context(output, ("GITHUB_SHA", "2222"), needs));
        var unset = new OracleAotGateCommand(Context(output, needs));

        var wrong = Assert.Throws<ToolFailure>(() => other.Run(args));
        var missing = Assert.Throws<ToolFailure>(() => unset.Run(args));

        GateAssert.Names(wrong.Message, $"is for commit {OracleArtifactFixture.Commit}, this gate is for commit 2222");
        GateAssert.Names(missing.Message, "GITHUB_SHA is not set");
    }

    [Theory]
    [InlineData("""{"oracle":{"result":"failure"},"oracle-aot-leg":{"result":"success"}}""", "oracle: failure")]
    [InlineData("""{"oracle":{"result":"success"},"oracle-aot-leg":{"result":"skipped"}}""", "oracle-aot-leg: skipped")]
    [InlineData("""{"oracle":{"result":"success"}}""", "oracle-aot-leg: not in the needs results")]
    public void TheGateCommandHonoursTheNeedsEnvironmentVariable(string needs, string cause)
    {
        using var artifacts = new OracleArtifactFixture();
        using var output = new StringWriter();
        var sha = ("GITHUB_SHA", OracleArtifactFixture.Commit);
        var command = new OracleAotGateCommand(Context(output, sha, ("NEEDS", needs)));

        var failure = Assert.Throws<ToolFailure>(() => command.Run([OracleArtifactFixture.Channel, artifacts.Root]));

        GateAssert.Names(failure.Message, cause);
    }

    [Fact]
    public void TheStepSummaryFileNamedByTheEnvironmentCarriesNoInjectedCommand()
    {
        using var artifacts = new OracleArtifactFixture();
        using var output = new StringWriter();
        var summary = Path.Join(Directory.CreateTempSubdirectory("gate-summary-").FullName, "summary.md");
        var tree = OracleArtifactFixture.TreeWith("x\n::add-mask::v.cs", "class C;");
        artifacts.SetTree(OracleArtifactFixture.AotOn, tree);
        var context = Context(
            output,
            ("GITHUB_SHA", OracleArtifactFixture.Commit),
            ("NEEDS", OracleArtifactFixture.Healthy),
            ("GITHUB_STEP_SUMMARY", summary));

        var code = new OracleAotGateCommand(context).Run([OracleArtifactFixture.Channel, artifacts.Root]);

        var text = File.ReadAllText(summary);
        var injected = text.Contains("\n::", StringComparison.Ordinal);
        var reported = text.Contains("only in NativeAOT on", StringComparison.Ordinal);
        Assert.Equal(0, code);
        Assert.False(injected, "an injected line in the step summary");
        Assert.True(reported, "the report is in the summary");
    }

    private static ToolContext Healthy(StringWriter output)
    {
        return Context(output, ("GITHUB_SHA", OracleArtifactFixture.Commit), ("NEEDS", OracleArtifactFixture.Healthy));
    }

    private static ToolContext Context(StringWriter output, params (string Name, string Value)[] variables)
    {
        var map = variables.ToDictionary(v => v.Name, v => v.Value);
        return new ToolContext(output, name => map.GetValueOrDefault(name));
    }
}
