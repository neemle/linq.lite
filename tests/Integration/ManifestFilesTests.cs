using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ManifestFilesTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "manifests-" + Guid.NewGuid().ToString("N"));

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
    }

    [Fact]
    public void AFileThatHoldsNoManifestIsRefused()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "leg-0.json"), "null");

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
}
