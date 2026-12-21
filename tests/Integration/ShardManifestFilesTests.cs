using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardManifestFilesTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "shards-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void ShardManifestsWrittenAreReadBackEqualInTheOrderOfTheirFileNames()
    {
        var shards = ShardManifests.Complete(OwnListing.Cases, 3);
        foreach (var shard in shards.AsEnumerable().Reverse())
        {
            ManifestFiles.Write(directory, $"shard-{shard.Index}.json", shard);
        }

        var read = ManifestFiles.ReadAll<ShardManifest>(directory, "shard-*.json");

        Assert.Equal(shards, read);
    }

    [Fact]
    public void OnlyTheFilesOfTheNamedPatternAreRead()
    {
        var shards = ShardManifests.Complete(OwnListing.Cases, 2);
        ManifestFiles.Write(directory, "shard-0.json", shards[0]);
        File.WriteAllText(Path.Combine(directory, "result-0-0.xml"), "<assemblies />");

        Assert.Single(ManifestFiles.ReadAll<ShardManifest>(directory, "shard-*.json"));
    }

    [Fact]
    public void AFileThatHoldsNoManifestIsRefused()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "shard-0.json"), "null");

        Assert.Throws<ToolFailure>(() => ManifestFiles.ReadAll<ShardManifest>(directory, "shard-*.json"));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }
}
