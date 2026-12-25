using System.Globalization;
using System.Text.RegularExpressions;
using LinqLite.Emit;
using LinqLite.Oracle;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The run of the whole oracle corpus before a release: the selection, its shards in full.yml and their gates.
public sealed class OracleFullRunTests
{
    // The most records a shard may hold on average: shards of about 94,000 records ran in 9 minutes on CI.
    private const int PerShard = 130_000;

    private static readonly ChainFamily[] Lengths = [ChainFamily.Length3, ChainFamily.Length4, ChainFamily.Length5];

    [Fact]
    public void TheFullRunTakesEveryShapeAndItsShardsStayWithinTheSizeThatIsKnownToRun()
    {
        var table = ChainWalk.TableShapes();
        var covering = FamilySelections.All(table, false);
        var whole = FamilySelections.All(table, true);

        Assert.All(whole.Where(selection => selection.Derived),
            selection => Assert.Equal(selection.Total, selection.Shapes.Count));
        Assert.All(whole, selection => Assert.DoesNotContain(" covering ", selection.Line, StringComparison.Ordinal));
        Assert.All(Lengths, family => Assert.True(Of(covering, family) < Of(whole, family)));
        var records = ExpectedCount.From(new OracleSet([.. Corpus.Entries], whole));
        var shards = Shards(Workflow());
        TestContext.Current.TestOutputHelper!.WriteLine(records + " records, " + shards + " shards, "
            + (records / shards) + " a shard");
        Assert.True(records / shards <= PerShard, records + " records in " + shards + " shards");
    }

    [Fact]
    public void EveryMatrixOfTheWorkflowHoldsEveryShardOnceAndSetsTheFullRun()
    {
        var workflow = Workflow();
        var count = Shards(workflow);
        var matrices = Regex.Matches(workflow, @"shard: \[([0-9,\s]+)\]");

        Assert.Equal(3, matrices.Count);
        Assert.All(matrices, matrix => Assert.Equal(Enumerable.Range(0, count), matrix.Groups[1].Value.Split(',')
            .Select(text => int.Parse(text.Trim(), CultureInfo.InvariantCulture))));
        Assert.All(Regex.Matches(workflow, @"\$\{\{ matrix\.shard \}\}/([0-9]+)"),
            use => Assert.Equal(count, int.Parse(use.Groups[1].Value, CultureInfo.InvariantCulture)));
        Assert.Contains("  " + OracleSet.WholeVariable + ": \"1\"\n", workflow, StringComparison.Ordinal);
    }

    [Fact]
    public void TheShardsOfAStreamedWalkHoldEveryRecordOnceAndARepeatedEntryIsRefused()
    {
        var families = FamilySelections.All(ChainWalk.TableShapes(), false)
            .Select(family => family with { Shapes = [.. family.Shapes.Where((_, at) => at % 64 == 0)] })
            .ToList();
        var set = new OracleSet([.. Corpus.Entries], families);
        var held = set.Chains().Select(chain => chain.Id).Order(StringComparer.Ordinal).ToList();

        var shards = Enumerable.Range(0, 3).Select(at => OracleProgram.Build(set, new ShardSpec(at, 3))).ToList();

        Assert.All(shards, shard => Assert.Equal(held.Count, shard.WholeRecords));
        Assert.Equal(held, shards.SelectMany(shard => shard.Ids).Order(StringComparer.Ordinal));
        var repeated = new OracleSet([.. Corpus.Entries, Corpus.Entries[0]], families);
        var failure = Assert.Throws<InvalidOperationException>(() => OracleProgram.Build(repeated));
        Assert.StartsWith("Chain ids repeat: ", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheGateOfOneShardPassesOnItsFiveArtifactsAloneAndNamesAnotherShardOrAChangedResult()
    {
        using var artifacts = new OracleArtifactFixture();
        foreach (var slot in OracleArtifactFixture.Slots)
        {
            artifacts.Edit(slot, manifest => OracleArtifactFixture.WithFact(manifest, "shard", "1/4"));
            artifacts.Write(slot, "gen.txt", "shard: 1/4\nwhole: 24\n" + OracleArtifactFixture.CountsLine + "\n");
        }

        Assert.Null(Gate(artifacts, 1));
        GateAssert.Names(Gate(artifacts, 2), "is of shard 1/4, this gate reads 2/4");

        artifacts.Write(OracleArtifactFixture.JitOn, "output-off.txt", OracleArtifactFixture.OutputWithoutFirstLine());
        GateAssert.Names(Gate(artifacts, 1), "JIT on differs from JIT off");

        artifacts.Remove(OracleArtifactFixture.AotOn);
        GateAssert.Names(Gate(artifacts, 1), "the artifact of oracle-aot/on for shard 1/4 is missing");
    }

    [Fact]
    public void TheSumsCommandPassesOnlyOnEveryShardOnceNoneCoveringAndAllRecords()
    {
        var root = Directory.CreateTempSubdirectory("oracle-sums-").FullName;
        try
        {
            Gen(root, 0, "all 2 of 2", 4);
            GateAssert.Names(Sums(root), "shard 1/2 has not exactly one gen file");

            Gen(root, 1, "all 2 of 2", 6);
            Assert.Null(Sums(root));

            Gen(root, 1, "all 2 of 2", 5);
            GateAssert.Names(Sums(root), "the shards hold 9 records, the whole set holds 10");

            Gen(root, 1, "covering 1 of 2", 6);
            GateAssert.Names(Sums(root), "a shard wrote a covering set");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    private static int Of(IReadOnlyList<FamilySelection> selections, ChainFamily family) =>
        selections.Single(selection => selection.Family == family).Shapes.Count;

    private static string Workflow() =>
        File.ReadAllText(Path.Join(RepoRoot.Find(), ".github", "workflows", "full.yml")).ReplaceLineEndings("\n");

    private static int Shards(string workflow) => int.Parse(
        Regex.Match(workflow, "oracle-sums \"[^\"]+\" ([0-9]+)").Groups[1].Value, CultureInfo.InvariantCulture);

    private static string? Gate(OracleArtifactFixture artifacts, int shard)
    {
        var input = new OracleGateInput(
            OracleArtifactFixture.Channel, artifacts.Root, OracleArtifactFixture.Commit, null)
        {
            Only = new ShardSpec(shard, 4),
        };
        try
        {
            OracleAotGate.Run(input, _ => { });
            return null;
        }
        catch (ToolFailure failure)
        {
            return failure.Message;
        }
    }

    private static void Gen(string root, int shard, string mode, int records)
    {
        var folder = Directory.CreateDirectory(Path.Join(root, "shard-" + shard)).FullName;
        File.WriteAllText(Path.Join(folder, "gen.txt"), "mode: Length3 " + mode + "\nshard: " + shard
            + "/2\nwhole: 10\n1 1 1 0 " + records + "\n");
    }

    private static string? Sums(string root)
    {
        using var output = new StringWriter();
        var command = new OracleSumsCommand(new ToolContext(output, _ => null));
        try
        {
            command.Run([root, "2"]);
            return null;
        }
        catch (ToolFailure failure)
        {
            return failure.Message;
        }
    }
}
