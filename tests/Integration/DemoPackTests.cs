using System.Security.Cryptography;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoPackTests
{
    private const string Commit = "5555";

    [Fact]
    public void AnAotPackWritesOneManifestPerModeFolderWithTheBinaryBytesAndDigest()
    {
        using var work = new DemoPackWork().Aot();

        var manifests = DemoPacker.Pack("demo-aot", "10.0.x", Commit, work.Root, null);

        Assert.Equal(["off", "on"], manifests.Select(m => m.Identity.Mode).ToList());
        foreach (var mode in new[] { "off", "on" })
        {
            var read = ManifestFiles.ReadAll<ArtifactManifest>(Path.Join(work.Root, mode), "manifest.json")[0];
            var bytes = File.ReadAllBytes(Path.Join(work.Root, mode, "Demo"));
            var file = Assert.Single(read.Files);
            Assert.True(read.Identity == new ArtifactIdentity("demo-aot", "10.0.x", mode, Commit), "the identity");
            Assert.Equal("Demo", file.Path);
            Assert.Equal(bytes.Length, file.Bytes);
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(bytes)), file.Sha256);
        }
    }

    [Fact]
    public void AJitPackListsEveryFileOfTheBinFolderSortedAndNothingElse()
    {
        using var work = new DemoPackWork().Jit();

        var manifests = DemoPacker.Pack("demo-jit", "10.0.x", Commit, work.Root, null);

        var names = manifests[1].Files.Select(f => f.Path).ToList();
        Assert.Equal(["bin/Demo.dll", "bin/Demo.runtimeconfig.json", "bin/sub/Helper.dll"], names);
    }

    [Fact]
    public void AnAotPackRecordsTheInfoLineOfEachModeWhenItIsGivenTheLog()
    {
        using var work = new DemoPackWork().Aot();
        var log = work.WriteLog(1);

        var manifests = DemoPacker.Pack("demo-aot", "10.0.x", Commit, work.Root, log);

        Assert.Equal(work.Info("off"), manifests[0].Facts["info"]);
        Assert.Equal(work.Info("on"), manifests[1].Facts["info"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void ALogWithoutExactlyOneInfoLinePerModeIsRefusedByName(int lines)
    {
        using var work = new DemoPackWork().Aot();
        var log = work.WriteLog(lines);

        var failure = Assert.Throws<ToolFailure>(() => DemoPacker.Pack("demo-aot", "10.0.x", Commit, work.Root, log));

        GateAssert.Names(failure.Message, "info lines of mode");
    }

    [Fact]
    public void AnUnknownKindAndAnEmptyChannelAreRefusedByName()
    {
        using var work = new DemoPackWork().Aot();

        var kind = Assert.Throws<ToolFailure>(() => DemoPacker.Pack("demo-x", "10.0.x", Commit, work.Root, null));
        var channel = Assert.Throws<ToolFailure>(() => DemoPacker.Pack("demo-aot", " ", Commit, work.Root, null));

        GateAssert.Names(kind.Message, "unknown kind demo-x, expected one of demo-aot, demo-jit");
        GateAssert.Names(channel.Message, "the channel and the commit must not be empty");
    }

    [Fact]
    public void AMissingModeFolderAMissingBinaryAndAnEmptyBinaryAreRefusedByName()
    {
        using var work = new DemoPackWork().Aot();
        File.WriteAllText(Path.Join(work.Root, "on", "Demo"), "");
        Directory.Delete(Path.Join(work.Root, "off"), true);

        var folder = Assert.Throws<ToolFailure>(() => DemoPacker.Pack("demo-aot", "10.0.x", Commit, work.Root, null));
        Directory.CreateDirectory(Path.Join(work.Root, "off"));
        var missing = Assert.Throws<ToolFailure>(() => DemoPacker.Pack("demo-aot", "10.0.x", Commit, work.Root, null));
        File.WriteAllText(Path.Join(work.Root, "off", "Demo"), "native");
        var empty = Assert.Throws<ToolFailure>(() => DemoPacker.Pack("demo-aot", "10.0.x", Commit, work.Root, null));

        GateAssert.Names(folder.Message, "the folder of mode off is missing");
        GateAssert.Names(missing.Message, "Demo is missing in");
        GateAssert.Names(empty.Message, "Demo is empty in");
    }

    [Fact]
    public void APackIntoAFolderThatHoldsAManifestAlreadyIsRefusedAndWritesNothing()
    {
        using var work = new DemoPackWork().Aot();
        DemoPacker.Pack("demo-aot", "10.0.x", Commit, work.Root, null);
        var before = File.ReadAllText(Path.Join(work.Root, "off", "manifest.json"));

        var failure = Assert.Throws<ToolFailure>(() => DemoPacker.Pack("demo-aot", "11.0.x", Commit, work.Root, null));

        GateAssert.Names(failure.Message, "holds a manifest.json already");
        Assert.Equal(before, File.ReadAllText(Path.Join(work.Root, "off", "manifest.json")));
    }
}
