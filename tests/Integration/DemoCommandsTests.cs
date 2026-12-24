using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoCommandsTests
{
    [Theory]
    [InlineData("demo-pack", "usage: demo-pack")]
    [InlineData("demo-verify", "usage: demo-verify")]
    [InlineData("instr-leg", "usage: instr-leg <sdk> <index>/<count> <out dir> <binaries dir>")]
    public void TheCommandsAreRegisteredAndRefuseAnArgumentListOfTheWrongSize(string name, string usage)
    {
        using var error = new StringWriter();

        var code = Commands.Run([name], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), usage);
    }

    [Fact]
    public void TheLegGivenTheOldThreeArgumentsIsRefusedBecauseItHasNoBinariesFolder()
    {
        using var error = new StringWriter();

        var code = Commands.Run(["instr-leg", "11.0.x", "0/4", "out"], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), "<binaries dir>");
    }

    [Fact]
    public void VerifyPrintsOneLineWithTheLabelTheBytesAndThePathOfEachVerifiedBinary()
    {
        using var demo = new DemoArtifactFixture();
        using var output = new StringWriter();
        var command = new DemoVerifyCommand(Context(output, ("GITHUB_SHA", DemoArtifactFixture.Commit)));

        var code = command.Run([DemoArtifactFixture.Channel, demo.Root]);

        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(0, code);
        Assert.Equal(InstrBinaries.Labels.Count, lines.Length);
        GateAssert.Raw(lines[2], "verified off-aot 10 bytes ");
        GateAssert.Names(lines[2], demo.FileOf("demo-aot", "off", "Demo"));
    }

    [Fact]
    public void VerifyReadsTheCommitFromGithubShaAndRefusesWhenItIsNotSetOrIsAnother()
    {
        using var demo = new DemoArtifactFixture();
        using var output = new StringWriter();
        string[] args = [DemoArtifactFixture.Channel, demo.Root];

        var unset = Assert.Throws<ToolFailure>(() => new DemoVerifyCommand(Context(output)).Run(args));
        var other = Assert.Throws<ToolFailure>(
            () => new DemoVerifyCommand(Context(output, ("GITHUB_SHA", "6666"))).Run(args));

        GateAssert.Names(unset.Message, "GITHUB_SHA is not set");
        GateAssert.Names(other.Message, "this verification is for commit 6666");
    }

    [Fact]
    public void PackReadsKindChannelAndFolderInThatOrderAndTheCommitFromGithubSha()
    {
        using var work = new DemoPackWork().Aot();
        using var output = new StringWriter();
        var command = new DemoPackCommand(Context(output, ("GITHUB_SHA", "7777")));

        var code = command.Run(["demo-aot", "10.0.x", work.Root]);

        var read = ManifestFiles.ReadAll<ArtifactManifest>(Path.Join(work.Root, "on"), "manifest.json")[0];
        Assert.Equal(0, code);
        Assert.True(read.Identity == new ArtifactIdentity("demo-aot", "10.0.x", "on", "7777"), "the identity");
        GateAssert.Names(output.ToString(), "demo-aot/off 10.0.x: 1 files packed");
        GateAssert.Names(output.ToString(), "  Demo 10 bytes");
    }

    [Fact]
    public void PackWithoutGithubShaIsRefusedByNameAndWritesNothing()
    {
        using var work = new DemoPackWork().Aot();
        using var output = new StringWriter();
        var command = new DemoPackCommand(Context(output));

        var failure = Assert.Throws<ToolFailure>(() => command.Run(["demo-aot", "10.0.x", work.Root]));

        GateAssert.Names(failure.Message, "GITHUB_SHA is not set");
        Assert.False(File.Exists(Path.Join(work.Root, "off", "manifest.json")), "a manifest was written");
    }

    [Fact]
    public void ThePackLogLineOfAChannelCannotInjectACommand()
    {
        using var work = new DemoPackWork().Aot();
        using var output = new StringWriter();
        var command = new DemoPackCommand(Context(output, ("GITHUB_SHA", "7777")));

        command.Run(["demo-aot", "x\n::add-mask::v", work.Root]);

        var injected = output.ToString().Contains("\n::", StringComparison.Ordinal);
        Assert.False(injected, "an injected line in the pack log");
    }

    [Fact]
    public void TheLegVerifiesItsArtifactsBeforeItStartsAnyMeasurement()
    {
        using var demo = new DemoArtifactFixture();
        using var output = new StringWriter();
        var command = new InstrLegCommand(Context(output, ("GITHUB_SHA", "8888")));

        var failure = Assert.Throws<ToolFailure>(
            () => command.Run([DemoArtifactFixture.Channel, "0/4", Path.Join(demo.Root, "out"), demo.Root]));

        GateAssert.Names(failure.Message, "this verification is for commit 8888");
        Assert.Equal("", output.ToString());
    }

    [Fact]
    public void TheLegBinariesAreTheDownloadedFilesRunTheWayTheyWereBuiltAndRunBefore()
    {
        using var demo = new DemoArtifactFixture();

        var binaries = InstrBinaries.FromArtifacts(demo.Root, DemoArtifactFixture.Channel, DemoArtifactFixture.Commit);

        Assert.Equal(InstrBinaries.Labels, binaries.Select(b => b.Label).ToList());
        Assert.Equal(["dotnet", demo.FileOf("demo-jit", "off", "bin/Demo.dll")], binaries[0].Command);
        Assert.Equal("0", binaries[1].Variables!["DOTNET_TieredCompilation"]);
        Assert.Equal("0", binaries[1].Variables!["DOTNET_TieredPGO"]);
        Assert.Equal("0", binaries[0].Variables!["DOTNET_ReadyToRun"]);
        Assert.Equal("0", binaries[1].Variables!["DOTNET_ReadyToRun"]);
        Assert.Equal([demo.FileOf("demo-aot", "off", "Demo")], binaries[2].Command);
        Assert.Null(binaries[3].Variables);
    }

    private static ToolContext Context(StringWriter output, params (string Name, string Value)[] variables)
    {
        var map = variables.ToDictionary(v => v.Name, v => v.Value);
        return new ToolContext(output, name => map.GetValueOrDefault(name));
    }
}
