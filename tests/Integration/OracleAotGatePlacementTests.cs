using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGatePlacementTests : IDisposable
{
    private readonly OracleArtifactFixture artifacts = new();

    [Theory]
    [InlineData("oracle", "failure")]
    [InlineData("oracle", "cancelled")]
    [InlineData("oracle", "skipped")]
    [InlineData("oracle-aot-leg", "failure")]
    [InlineData("oracle-aot-leg", "cancelled")]
    [InlineData("oracle-aot-leg", "skipped")]
    public void ANeededJobThatDidNotSucceedFailsTheGateBeforeAnyArtifactIsRead(string job, string result)
    {
        var other = job == "oracle" ? "oracle-aot-leg" : "oracle";
        var needs = $$$"""{"{{{job}}}":{"result":"{{{result}}}"},"{{{other}}}":{"result":"success"}}""";

        var (published, failure) = artifacts.Attempt(needs);

        GateAssert.Names(failure, $"{job}: {result}");
        Assert.Empty(published);
    }

    [Theory]
    [InlineData("oracle")]
    [InlineData("oracle-aot-leg")]
    public void ANeedsObjectThatLacksANeededJobIsRefusedByName(string lacking)
    {
        var present = lacking == "oracle" ? "oracle-aot-leg" : "oracle";
        var needs = $$$"""{"{{{present}}}":{"result":"success"},"channels":{"result":"success"}}""";

        var (published, failure) = artifacts.Attempt(needs);

        GateAssert.Names(failure, $"{lacking}: not in the needs results");
        Assert.Empty(published);
    }

    [Theory]
    [InlineData(OracleArtifactFixture.JitOn)]
    [InlineData(OracleArtifactFixture.AotOff)]
    [InlineData(OracleArtifactFixture.AotOn)]
    public void AnArtifactThatWasNeverUploadedIsNamed(string slot)
    {
        artifacts.Remove(slot);

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, $"the artifact of {slot} is missing");
    }

    [Fact]
    public void NoArtifactAtAllNamesEverySlot()
    {
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            artifacts.Remove(slot);
        }

        var (_, failure) = artifacts.Attempt();

        foreach (var slot in OracleArtifactFixture.Slots)
        {
            GateAssert.Names(failure, $"the artifact of {slot} is missing");
        }
    }

    [Fact]
    public void ADownloadFolderThatDoesNotExistFailsClosed()
    {
        var absent = Path.Join(artifacts.Root, "never-downloaded");

        var failure = Assert.Throws<ToolFailure>(
            () => OracleAotGate.Run(
                OracleArtifactFixture.Channel,
                absent,
                OracleArtifactFixture.Commit,
                OracleArtifactFixture.Healthy,
                _ => { }));

        GateAssert.Names(failure.Message, "the artifact of oracle-jit/on is missing");
    }

    [Fact]
    public void ALegThatAppearsTwiceIsNamedWithBothFolders()
    {
        artifacts.Duplicate(OracleArtifactFixture.AotOn, "oracle-aot-10.0.x-on-again");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the artifact of oracle-aot/on appears 2 times");
        GateAssert.Names(failure, "oracle-aot-10.0.x-on-again");
    }

    [Fact]
    public void AnArtifactOfAnotherChannelIsNamedAndItsSlotStaysMissing()
    {
        artifacts.Edit(OracleArtifactFixture.AotOn, m => m with { Identity = m.Identity with { Channel = "11.0.x" } });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "is for channel 11.0.x, this gate is for channel 10.0.x");
        GateAssert.Names(failure, "the artifact of oracle-aot/on is missing");
    }

    [Fact]
    public void AnArtifactOfAnotherCommitIsNamed()
    {
        artifacts.Edit(OracleArtifactFixture.AotOff, m => m with { Identity = m.Identity with { Commit = "2222" } });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, $"is for commit 2222, this gate is for commit {OracleArtifactFixture.Commit}");
    }

    [Fact]
    public void AnArtifactThatClaimsTheOtherModeDuplicatesOneSlotAndLeavesTheOtherMissing()
    {
        artifacts.Edit(OracleArtifactFixture.AotOn, m => m with { Identity = m.Identity with { Mode = "off" } });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the artifact of oracle-aot/off appears 2 times");
        GateAssert.Names(failure, "the artifact of oracle-aot/on is missing");
    }

    [Fact]
    public void AnArtifactOfAnUnknownKindIsNamed()
    {
        artifacts.Edit(OracleArtifactFixture.AotOn, m => m with { Identity = m.Identity with { Kind = "demo-aot" } });

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "(demo-aot/on) is of an unknown kind and mode");
    }

    [Fact]
    public void ArtifactsAreClassifiedByTheirManifestAndNeverByTheirFolderName()
    {
        artifacts.Rename(OracleArtifactFixture.JitOn, "download-1");
        artifacts.Rename(OracleArtifactFixture.AotOff, "download-2");
        artifacts.Rename(OracleArtifactFixture.AotOn, "download-3");

        var (_, failure) = artifacts.Attempt();

        Assert.Null(failure);
    }

    [Fact]
    public void AManifestThatIsNotReadableIsRefusedWithItsFolder()
    {
        File.WriteAllText(Path.Join(artifacts.FolderOf(OracleArtifactFixture.AotOn), "manifest.json"), "{}");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-aot-10.0.x-on is not readable");
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }
}
