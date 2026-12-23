using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardFilesTests : IDisposable
{
    private readonly DirectoryInfo work = Directory.CreateTempSubdirectory("shard-files-");

    [Fact]
    public void TheNamesOfTheManifestAndOfTheResultFilesCarryTheProjectAndTheIndex()
    {
        Assert.Equal("shard-Allocation-3.json", ShardFiles.Manifest("Allocation", 3));
        Assert.Equal("Integration-0", ShardFiles.Label("Integration", 0));
        Assert.StartsWith("shard-", ShardFiles.Manifest("Integration", 12), StringComparison.Ordinal);
    }

    [Fact]
    public void TheSameIndexOfTwoProjectsGivesTwoFilesThatShareOneDirectoryAndAreBothRead()
    {
        var both = ShardGateFixture.Both();
        foreach (var manifest in both)
        {
            var file = ShardFiles.Manifest(manifest.Identity.Project, manifest.Index);
            ManifestFiles.Write(work.FullName, file, manifest);
        }

        var read = ManifestFiles.ReadAll<ShardManifest>(work.FullName, ShardFiles.ManifestPattern);

        Assert.Equal(both.Count, Directory.GetFiles(work.FullName).Length);
        Assert.Equal(both.OrderBy(m => ShardFiles.Manifest(m.Identity.Project, m.Index), StringComparer.Ordinal), read);
    }

    [Fact]
    public void AManifestKeepsItsProjectChannelShardListingSelectionAndTotalsThroughTheFile()
    {
        var manifest = ShardGateFixture.Integrations[2];

        ManifestFiles.Write(work.FullName, ShardFiles.Manifest("Integration", 2), manifest);
        var read = ManifestFiles.ReadAll<ShardManifest>(work.FullName, ShardFiles.ManifestPattern).Single();

        Assert.Equal(manifest, read);
        Assert.Equal("Integration", read.Identity.Project);
        Assert.Equal(ShardGateFixture.Channel, read.Identity.Channel);
        Assert.Equal(manifest.Listing.Names, read.Listing.Names);
        Assert.Equal(manifest.Selection.Names, read.Selection.Names);
    }

    [Fact]
    public void AManifestBuiltFromTheListingCountsWhatItSelectedAndDigestsTheirNames()
    {
        var listing = OwnListing.Cases;
        var spec = new ShardSpec(1, 3);
        var selected = listing.Where(c => spec.Owns(c.DisplayName)).ToList();

        var totals = ShardManifests.Clean(selected.Count);
        var manifest = ShardManifest.Of(ShardManifests.Own, spec, listing, selected, totals);

        Assert.Equal(listing.Count, manifest.Listing.Count);
        Assert.Equal(selected.Count, manifest.Selection.Count);
        Assert.Equal(ListingDigest.Of(listing), manifest.Listing.Digest);
        Assert.Equal(NameDigest.Of(selected.Select(c => c.DisplayName)), manifest.Selection.Names);
        Assert.Equal(ShardManifests.Own, manifest.Identity);
    }

    [Theory]
    [InlineData("Allocation")]
    [InlineData("Integration")]
    public void TheProjectNameIsTheNameOfTheTestProjectDirectoryWhateverTheWayItIsWritten(string project)
    {
        var directory = Path.Join(work.FullName, project);

        Assert.Equal(project, TestProject.NameOf(directory));
        Assert.Equal(project, TestProject.NameOf(directory + Path.DirectorySeparatorChar));
    }

    public void Dispose()
    {
        work.Delete(true);
    }
}
