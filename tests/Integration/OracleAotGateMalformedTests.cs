using System.Text.Json.Nodes;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleAotGateMalformedTests : IDisposable
{
    private readonly OracleArtifactFixture artifacts = new();

    [Theory]
    [InlineData("identity-null")]
    [InlineData("kind-null")]
    [InlineData("commit-null")]
    [InlineData("facts-null")]
    [InlineData("fact-value-null")]
    [InlineData("files-null")]
    [InlineData("files-entry-null")]
    [InlineData("files-entry-path-null")]
    [InlineData("files-entry-digest-null")]
    public void AManifestWithAMissingPartIsRefusedWithAMessageThatNamesTheManifest(string damage)
    {
        artifacts.CorruptManifest(OracleArtifactFixture.AotOn, node => Damage(node, damage));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "oracle-aot-10.0.x-on is not valid");
    }

    [Theory]
    [InlineData("[null]")]
    [InlineData("""[{"Path":null,"Bytes":1,"Sha256":"00"}]""")]
    [InlineData("""[{"Path":"a.cs","Bytes":1,"Sha256":null}]""")]
    public void AnIndexWithAnEntryThatLacksAPathOrADigestIsReportedAndTheGateStillPasses(string index)
    {
        artifacts.Write(OracleArtifactFixture.AotOn, "gen-index.json", index);

        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        GateAssert.Names(published, "the index holds an entry without a path or without a digest");
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"oracle":""")]
    [InlineData("{")]
    public void NeedsResultsThatAreNotJsonAreRefusedByName(string needs)
    {
        var (published, failure) = artifacts.Attempt(needs);

        GateAssert.Names(failure, "the needs results are not valid JSON");
        Assert.Empty(published);
    }

    [Theory]
    [InlineData("1 2 3 4 99999999999999999999999")]
    [InlineData("1 2 3 4")]
    [InlineData("1 2 3 4 5 6")]
    [InlineData("1 2 3 4 -5")]
    public void ACountLineThatIsNotFiveBoundedWholeNumbersIsRefusedByName(string line)
    {
        artifacts.Write(OracleArtifactFixture.JitOn, "gen.txt", "coverage\n" + line + "\n");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "does not end with the line of five counts");
    }

    [Fact]
    public void AProgramDigestThatNoArtifactRecordedIsRefusedForEveryArtifact()
    {
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            artifacts.Edit(slot, m => OracleArtifactFixture.WithFact(m, "program_sha256", null));
        }

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the artifacts were not built from one oracle program");
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            GateAssert.Names(failure, $"{slot}: not recorded");
        }
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }

    private static void Damage(JsonObject manifest, string damage)
    {
        var first = new JsonObject { ["Path"] = "output.txt", ["Bytes"] = 1, ["Sha256"] = "00" };
        switch (damage)
        {
            case "identity-null": manifest["Identity"] = null; break;
            case "kind-null": manifest["Identity"]!["Kind"] = null; break;
            case "commit-null": manifest["Identity"]!["Commit"] = null; break;
            case "facts-null": manifest["Facts"] = null; break;
            case "fact-value-null": manifest["Facts"]!["counts"] = null; break;
            case "files-null": manifest["Files"] = null; break;
            case "files-entry-null": manifest["Files"] = new JsonArray { null, first }; break;
            case "files-entry-path-null": first["Path"] = null; manifest["Files"] = new JsonArray(first); break;
            default: first["Sha256"] = null; manifest["Files"] = new JsonArray(first); break;
        }
    }
}
