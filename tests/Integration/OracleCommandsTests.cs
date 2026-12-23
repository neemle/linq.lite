using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleCommandsTests : IDisposable
{
    private static readonly string[] Names = ["GITHUB_SHA", "NEEDS", "GITHUB_STEP_SUMMARY"];

    private readonly Dictionary<string, string?> saved = Names.ToDictionary(n => n, Environment.GetEnvironmentVariable);

    [Theory]
    [InlineData("oracle-pack")]
    [InlineData("oracle-aot-gate")]
    public void BothCommandsAreRegisteredAndRefuseAnArgumentListOfTheWrongSize(string name)
    {
        var code = Commands.Run([name]);

        Assert.Equal(1, code);
    }

    [Fact]
    public void AnUnknownCommandIsStillUsageAndNeverTheOracleCommands()
    {
        var code = Commands.Run(["oracle-unknown"]);

        Assert.Equal(2, code);
    }

    [Fact]
    public void PackReadsKindModeAndChannelInThatOrderAndTheCommitFromGithubSha()
    {
        using var work = new OraclePackWork().Prepared("off", withTree: false);
        Environment.SetEnvironmentVariable("GITHUB_SHA", "4444");

        var code = new OraclePackCommand(work.ProgramPath).Run(["oracle-aot", "off", "11.0.x", work.Work, work.Out()]);

        var read = ManifestFiles.ReadAll<ArtifactManifest>(work.Out(), "manifest.json")[0];
        Assert.Equal(0, code);
        Assert.True(read.Identity == new ArtifactIdentity("oracle-aot", "11.0.x", "off", "4444"), "the identity");
    }

    [Fact]
    public void PackWithoutGithubShaIsRefusedByName()
    {
        using var work = new OraclePackWork().Prepared("on");
        Environment.SetEnvironmentVariable("GITHUB_SHA", null);

        var failure = Assert.Throws<ToolFailure>(
            () => new OraclePackCommand(work.ProgramPath).Run(["oracle-jit", "on", "10.0.x", work.Work, work.Out()]));

        GateAssert.Names(failure.Message, "GITHUB_SHA is not set");
    }

    [Fact]
    public void TheGateCommandTakesTheChannelFromItsFirstArgumentAndTheCommitAndNeedsFromTheEnvironment()
    {
        using var artifacts = new OracleArtifactFixture();
        Environment.SetEnvironmentVariable("GITHUB_SHA", OracleArtifactFixture.Commit);
        Environment.SetEnvironmentVariable("NEEDS", OracleArtifactFixture.Healthy);
        Environment.SetEnvironmentVariable("GITHUB_STEP_SUMMARY", null);

        var code = new OracleAotGateCommand().Run([OracleArtifactFixture.Channel, artifacts.Root]);
        var other = Assert.Throws<ToolFailure>(() => new OracleAotGateCommand().Run(["11.0.x", artifacts.Root]));

        Assert.Equal(0, code);
        GateAssert.Names(other.Message, "is for channel 10.0.x, this gate is for channel 11.0.x");
    }

    [Fact]
    public void TheGateCommandReadsTheCommitFromGithubShaAndRefusesWhenItIsNotSet()
    {
        using var artifacts = new OracleArtifactFixture();
        Environment.SetEnvironmentVariable("NEEDS", OracleArtifactFixture.Healthy);
        string[] args = [OracleArtifactFixture.Channel, artifacts.Root];
        Environment.SetEnvironmentVariable("GITHUB_SHA", "2222");

        var other = Assert.Throws<ToolFailure>(() => new OracleAotGateCommand().Run(args));
        Environment.SetEnvironmentVariable("GITHUB_SHA", null);
        var unset = Assert.Throws<ToolFailure>(() => new OracleAotGateCommand().Run(args));

        GateAssert.Names(other.Message, $"is for commit {OracleArtifactFixture.Commit}, this gate is for commit 2222");
        GateAssert.Names(unset.Message, "GITHUB_SHA is not set");
    }

    [Theory]
    [InlineData("""{"oracle":{"result":"failure"},"oracle-aot-leg":{"result":"success"}}""", "oracle: failure")]
    [InlineData("""{"oracle":{"result":"success"},"oracle-aot-leg":{"result":"skipped"}}""", "oracle-aot-leg: skipped")]
    [InlineData("""{"oracle":{"result":"success"}}""", "oracle-aot-leg: not in the needs results")]
    public void TheGateCommandHonoursTheNeedsEnvironmentVariable(string needs, string cause)
    {
        using var artifacts = new OracleArtifactFixture();
        Environment.SetEnvironmentVariable("GITHUB_SHA", OracleArtifactFixture.Commit);
        Environment.SetEnvironmentVariable("NEEDS", needs);
        Environment.SetEnvironmentVariable("GITHUB_STEP_SUMMARY", null);

        var failure = Assert.Throws<ToolFailure>(
            () => new OracleAotGateCommand().Run([OracleArtifactFixture.Channel, artifacts.Root]));

        GateAssert.Names(failure.Message, cause);
    }

    [Fact]
    public void TheStepSummaryFileOfTheGateCommandCarriesNoInjectedCommand()
    {
        using var artifacts = new OracleArtifactFixture();
        var summary = Path.Join(Directory.CreateTempSubdirectory("gate-summary-").FullName, "summary.md");
        var tree = OracleArtifactFixture.TreeWith("x\n::add-mask::v.cs", "class C;");
        artifacts.SetTree(OracleArtifactFixture.AotOn, tree);
        Environment.SetEnvironmentVariable("GITHUB_SHA", OracleArtifactFixture.Commit);
        Environment.SetEnvironmentVariable("NEEDS", OracleArtifactFixture.Healthy);
        Environment.SetEnvironmentVariable("GITHUB_STEP_SUMMARY", summary);

        var code = new OracleAotGateCommand().Run([OracleArtifactFixture.Channel, artifacts.Root]);

        var text = File.ReadAllText(summary);
        Assert.Equal(0, code);
        var injected = text.Contains("\n::", StringComparison.Ordinal);
        var reported = text.Contains("only in NativeAOT on", StringComparison.Ordinal);
        Assert.False(injected, "an injected line in the step summary");
        Assert.True(reported, "the report is in the summary");
    }

    [Fact]
    public void TheChannelOfThePackLogLineCannotInjectACommand()
    {
        using var work = new OraclePackWork().Prepared("off", withTree: false);
        Environment.SetEnvironmentVariable("GITHUB_SHA", "4444");
        using var written = new StringWriter();
        var console = Console.Out;
        Console.SetOut(written);
        try
        {
            string[] args = ["oracle-aot", "off", "x\n::add-mask::v", work.Work, work.Out()];
            new OraclePackCommand(work.ProgramPath).Run(args);
        }
        finally
        {
            Console.SetOut(console);
        }

        var injected = written.ToString().Contains("\n::", StringComparison.Ordinal);
        Assert.False(injected, "an injected line in the pack log");
    }

    public void Dispose()
    {
        foreach (var (name, value) in saved)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }
}
