using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGateBomAttackTests
{
    [Fact]
    public void BomOnlyOutputsDoNotContainOneRecord()
    {
        using var artifacts = new OracleArtifactFixture();

        foreach (var slot in OracleArtifactFixture.Slots)
        {
            artifacts.Write(slot, "gen.txt", "coverage\n1 1 1 1 1\n");
            artifacts.Write(slot, "output.txt", "\ufeff");

            // The fixture signs decoded text, so describe the actual BOM bytes.
            var description = ArtifactDigest.Describe(
                artifacts.FolderOf(slot),
                "output.txt");
            artifacts.Edit(
                slot,
                manifest => manifest with
                {
                    Files = manifest.Files
                        .Select(file => file.Path == "output.txt" ? description : file)
                        .ToList(),
                });
        }

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the output holds");
    }
}
