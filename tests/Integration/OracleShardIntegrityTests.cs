using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleShardIntegrityTests(OracleShardRuns runs)
    : IClassFixture<OracleShardRuns>
{
    [Fact]
    public void ADeclaredShardCannotBecomeTheWholeRunByLosingManifestMetadata()
    {
        using var artifacts = new OracleShardArtifacts();
        var run = runs.Shards.First();

        Assert.NotNull(OracleShardLine.Read(run.Printed));

        foreach (var slot in OracleArtifacts.Slots)
        {
            artifacts.Pack(slot, 0, run, runs.Records(run));
        }

        foreach (var artifact in LoadedArtifact.ReadAll(artifacts.Root))
        {
            var facts = artifact.Manifest.Facts.ToDictionary(
                pair => pair.Key,
                pair => pair.Value);

            Assert.True(facts.Remove(OracleArtifacts.ShardFact));

            ManifestFiles.Write(
                artifact.Folder,
                OracleArtifacts.Manifest,
                artifact.Manifest with { Facts = facts });
        }

        var jit = artifacts.Jit(null, out var jitReport);
        var aot = artifacts.Aot(null, out var aotReport);

        Assert.True(
            jit is not null && aot is not null,
            $"JIT accepted partial evidence: {jitReport}\n" +
            $"AOT accepted partial evidence: {aotReport}");
    }

    [Fact]
    public void ARecordFromAnotherShardCannotReplaceAMissingRecord()
    {
        using var artifacts = new OracleShardArtifacts();
        artifacts.Whole(runs.Whole);

        var records = runs.Shards
            .Select(run => runs.Records(run).ToArray())
            .ToArray();

        var populated = Enumerable.Range(0, records.Length)
            .Where(i => records[i].Length > 0)
            .ToArray();

        var donor = populated.First();
        var recipient = populated.Last();

        Assert.NotEqual(donor, recipient);
        Assert.DoesNotContain(records[donor][0], records[recipient]);

        records[recipient][0] = records[donor][0];

        for (var i = 0; i < runs.Shards.Count; i++)
        {
            foreach (var slot in OracleArtifacts.Slots)
            {
                artifacts.Pack(slot, i, runs.Shards[i], records[i]);
            }
        }

        var jit = artifacts.Jit(artifacts.WholeGen, out var jitReport);
        var aot = artifacts.Aot(artifacts.WholeGen, out var aotReport);

        Assert.True(
            jit is not null && aot is not null,
            $"JIT accepted duplicate coverage: {jitReport}\n" +
            $"AOT accepted duplicate coverage: {aotReport}");
    }
}
