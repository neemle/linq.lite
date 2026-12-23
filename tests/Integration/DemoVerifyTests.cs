using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoVerifyTests
{
    private const string Aot = DemoArtifactFixture.Aot;
    private const string Jit = DemoArtifactFixture.Jit;

    [Fact]
    public void FourIntactArtifactsGiveTheFourBinariesInTheOrderOfTheInstrLabels()
    {
        using var demo = new DemoArtifactFixture();

        var verified = DemoVerifier.Verify(demo.Root, DemoArtifactFixture.Channel, DemoArtifactFixture.Commit);

        Assert.Equal(InstrBinaries.Labels, verified.Select(v => v.Label).ToList());
        Assert.Equal(demo.FileOf(Jit, "off", "bin/Demo.dll"), verified[0].Path);
        Assert.Equal(demo.FileOf(Aot, "on", "Demo"), verified[3].Path);
        Assert.Equal(new FileInfo(verified[2].Path).Length, verified[2].Bytes);
    }

    [Fact]
    public void TheNativeBinariesGetTheExecutableBitAndTheManagedOnesDoNot()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var demo = new DemoArtifactFixture();
        var before = File.GetUnixFileMode(demo.FileOf(Aot, "off", "Demo"));

        DemoVerifier.Verify(demo.Root, DemoArtifactFixture.Channel, DemoArtifactFixture.Commit);

        Assert.False(before.HasFlag(UnixFileMode.UserExecute), "the downloaded binary starts without the bit");
        Assert.True(File.GetUnixFileMode(demo.FileOf(Aot, "off", "Demo")).HasFlag(UnixFileMode.UserExecute), "off");
        Assert.True(File.GetUnixFileMode(demo.FileOf(Aot, "on", "Demo")).HasFlag(UnixFileMode.UserExecute), "on");
        Assert.False(File.GetUnixFileMode(demo.FileOf(Jit, "on", "bin/Demo.dll")).HasFlag(UnixFileMode.UserExecute));
    }

    [Fact]
    public void NoBinaryGetsTheExecutableBitWhileAnyArtifactFailsItsCheck()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var demo = new DemoArtifactFixture();
        File.WriteAllText(demo.FileOf(Jit, "on", "bin/Demo.dll"), "managed on, but other bytes");

        var failure = demo.Attempt();

        GateAssert.Names(failure, "digest mismatch");
        Assert.False(File.GetUnixFileMode(demo.FileOf(Aot, "off", "Demo")).HasFlag(UnixFileMode.UserExecute));
    }

    [Fact]
    public void AMissingArtifactIsNamedWithItsKindAndMode()
    {
        using var demo = new DemoArtifactFixture();
        Directory.Delete(Path.Join(demo.Root, $"{Aot}-{DemoArtifactFixture.Channel}"), true);

        var failure = demo.Attempt();

        GateAssert.Names(failure, "the artifact of demo-aot/off is missing");
        GateAssert.Names(failure, "the artifact of demo-aot/on is missing");
        GateAssert.NamesNot(failure, "the artifact of demo-jit/off is missing");
    }

    [Fact]
    public void ADownloadFolderThatDoesNotExistNamesAllFourArtifactsAsMissing()
    {
        using var demo = new DemoArtifactFixture();
        var absent = Path.Join(demo.Root, "never-downloaded");

        var failure = Assert.Throws<ToolFailure>(
            () => DemoVerifier.Verify(absent, DemoArtifactFixture.Channel, DemoArtifactFixture.Commit));

        foreach (var slot in DemoArtifacts.Slots)
        {
            GateAssert.Names(failure.Message, $"the artifact of {slot} is missing");
        }
    }

    [Fact]
    public void AnArtifactOfAnotherChannelIsRefusedByNameAndItsSlotCountsAsMissing()
    {
        using var demo = new DemoArtifactFixture();

        var failure = demo.Attempt(channel: "10.0.x");

        GateAssert.Names(failure, "is for channel 11.0.x, this verification is for channel 10.0.x");
        GateAssert.Names(failure, "the artifact of demo-jit/on is missing");
    }

    [Fact]
    public void AnArtifactOfAnotherCommitIsRefusedByName()
    {
        using var demo = new DemoArtifactFixture();

        var failure = demo.Attempt(commit: "4444");

        GateAssert.Names(failure, $"is for commit {DemoArtifactFixture.Commit}, this verification is for commit 4444");
    }

    [Fact]
    public void TheOffArtifactGivenInTheFolderOfTheOnModeIsRefusedByName()
    {
        using var demo = new DemoArtifactFixture();
        Directory.Delete(demo.FolderOf(Aot, "on"), true);
        demo.CopyFolder(demo.FolderOf(Aot, "off"), demo.FolderOf(Aot, "on"));

        var failure = demo.Attempt();

        GateAssert.Names(failure, "is in a folder named on, but holds mode off");
        GateAssert.Names(failure, "the artifact of demo-aot/on is missing");
    }

    [Fact]
    public void AnAlteredBinaryOfTheSameSizeIsADigestMismatch()
    {
        using var demo = new DemoArtifactFixture();
        File.WriteAllText(demo.FileOf(Aot, "on", "Demo"), "native ON");

        var failure = demo.Attempt();

        GateAssert.Names(failure, "digest mismatch");
        GateAssert.Names(failure, "Demo has other content than the manifest records");
    }

    [Fact]
    public void AnAlteredBinaryOfAnotherSizeIsADigestMismatchThatNamesBothSizes()
    {
        using var demo = new DemoArtifactFixture();
        File.WriteAllText(demo.FileOf(Aot, "off", "Demo"), "shorter");

        var failure = demo.Attempt();

        GateAssert.Names(failure, "digest mismatch");
        GateAssert.Names(failure, "Demo has 7 bytes, the manifest records 10");
    }

    [Fact]
    public void AFileOfTheManagedFolderThatIsAlteredBelowTheTopIsFound()
    {
        using var demo = new DemoArtifactFixture();
        File.WriteAllText(demo.FileOf(Jit, "on", "bin/nested/Helper.dll"), "helper ON");

        var failure = demo.Attempt();

        GateAssert.Names(failure, "digest mismatch");
        GateAssert.Names(failure, "bin/nested/Helper.dll");
    }

    [Fact]
    public void TheSameArtifactTwiceIsRefusedAsADuplicate()
    {
        using var demo = new DemoArtifactFixture();
        demo.CopyFolder(demo.FolderOf(Aot, "off"), Path.Join(demo.Root, "again", "off"));

        var failure = demo.Attempt();

        GateAssert.Names(failure, "the artifact of demo-aot/off appears 2 times");
    }

    [Fact]
    public void AFileThatTheManifestDoesNotListIsRefused()
    {
        using var demo = new DemoArtifactFixture();
        File.WriteAllText(demo.FileOf(Jit, "off", "bin/Extra.dll"), "added after the build");

        var failure = demo.Attempt();

        GateAssert.Names(failure, "bin/Extra.dll is in the artifact and the manifest does not list it");
    }

    [Fact]
    public void AListedFileThatIsMissingIsRefused()
    {
        using var demo = new DemoArtifactFixture();
        File.Delete(demo.FileOf(Jit, "on", "bin/Demo.runtimeconfig.json"));

        var failure = demo.Attempt();

        GateAssert.Names(failure, "bin/Demo.runtimeconfig.json is listed in the manifest and missing");
    }

    [Fact]
    public void AManifestThatDoesNotListTheBinaryIsRefused()
    {
        using var demo = new DemoArtifactFixture();
        demo.Rewrite(Aot, "off", m => m with { Files = [] });

        var failure = demo.Attempt();

        GateAssert.Names(failure, "the manifest does not list the binary Demo");
    }

    [Theory]
    [InlineData("../Demo")]
    [InlineData("/etc/hostname")]
    [InlineData("bin/../Demo")]
    public void AManifestPathThatLeavesTheArtifactIsRefusedBeforeAnyFileIsRead(string path)
    {
        using var demo = new DemoArtifactFixture();
        demo.Rewrite(Aot, "on", m => m with { Files = [.. m.Files, new ArtifactFile(path, 1, "00")] });

        var failure = demo.Attempt();

        GateAssert.Names(failure, "which is not a path inside the artifact");
    }

    [Fact]
    public void AnUnreadableManifestIsNamed()
    {
        using var demo = new DemoArtifactFixture();
        File.WriteAllText(demo.FileOf(Aot, "off", "manifest.json"), "{ not json");

        var failure = demo.Attempt();

        GateAssert.Names(failure, "is not readable");
    }

    [Fact]
    public void AManifestOfAnUnknownKindIsRefused()
    {
        using var demo = new DemoArtifactFixture();
        demo.Rewrite(Aot, "on", m => m with { Identity = m.Identity with { Kind = "oracle-aot" } });

        var failure = demo.Attempt();

        GateAssert.Names(failure, "is of an unknown kind and mode");
    }
}
