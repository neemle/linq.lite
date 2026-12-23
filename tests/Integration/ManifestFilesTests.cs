using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ManifestFilesTests : IDisposable
{
    private readonly string directory = Path.Join(Path.GetTempPath(), "manifests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void LegManifestsWrittenAreReadBackEqualInTheOrderOfTheirIndexes()
    {
        var legs = InstrManifests.Legs(InstrManifests.RealNames(), 3);
        foreach (var leg in legs.AsEnumerable().Reverse())
        {
            ManifestFiles.Write(directory, leg);
        }

        var read = ManifestFiles.ReadAll(directory);

        Assert.Equal(legs.Select(l => l.Index), read.Select(l => l.Index));
        Assert.Equal(Names(legs), Names(read));
        Assert.Equal(legs[1].Scenarios[0].NetsText(), read[1].Scenarios[0].NetsText());
        Assert.Equal(legs[1].Shard, read[1].Shard);
        Assert.Equal(legs[1].Host, read[1].Host);
        Assert.Equal(legs[1].Calls, read[1].Calls);
    }

    [Fact]
    public void AFileThatHoldsNoManifestIsRefused()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Join(directory, "leg-0.json"), "null");

        Assert.Throws<ToolFailure>(() => ManifestFiles.ReadAll(directory));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    private static IEnumerable<string> Names(IEnumerable<LegManifest> legs)
    {
        return legs.SelectMany(l => l.Scenarios.Select(s => s.Name));
    }

    // Review provenance: LINQ-292, FULL pass, round 1.
    [Fact]
    public void RootedManifestFilenameSelectsItsAbsoluteDestination()
    {
        Directory.CreateDirectory(directory);
        var absolute = Path.GetFullPath(Path.Join(directory, "absolute.json"));

        var written = ManifestFiles.Write(directory, absolute, new { Value = 1 });

        Assert.Equal(absolute, written);
        Assert.True(File.Exists(absolute));
    }
}
