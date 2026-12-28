using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleShardGateTests(OracleShardRuns runs) : IClassFixture<OracleShardRuns>, IDisposable
{
    private readonly OracleShardArtifacts artifacts = new();

    [Fact]
    public void EveryShardPresentAndAddingUpPassesBothGates()
    {
        PackAll();

        var jit = artifacts.Jit(artifacts.WholeGen, out var jitText);
        var aot = artifacts.Aot(artifacts.WholeGen, out var aotText);

        Assert.True(jit is null, jit);
        Assert.True(aot is null, aot);
        GateAssert.Names(jitText, "every shard is present and their counts add up to the whole program");
        GateAssert.Names(jitText, $"shards: {OracleShardRuns.Count}");
        GateAssert.Names(aotText, "NativeAOT on identical to JIT on and to NativeAOT off");
        foreach (var shard in Enumerable.Range(0, OracleShardRuns.Count))
        {
            GateAssert.Names(jitText, $"shard {shard}/{OracleShardRuns.Count}: generator counts ");
            GateAssert.Names(aotText, $"shard {shard}/{OracleShardRuns.Count}: generated tree");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AShardWithNoArtifactIsNamedByBothGates(int shard)
    {
        PackAll();
        foreach (var slot in OracleArtifacts.Slots)
        {
            artifacts.Remove(slot, shard);
        }

        var jit = artifacts.Jit(artifacts.WholeGen, out _);
        var aot = artifacts.Aot(artifacts.WholeGen, out _);

        var label = $"for shard {shard}/{OracleShardRuns.Count} is missing";
        GateAssert.Names(jit, $"the artifact of oracle-jit/on {label}");
        foreach (var slot in OracleArtifacts.Slots)
        {
            GateAssert.Names(aot, $"the artifact of {slot} {label}");
        }
    }

    [Fact]
    public void AShardThatRanThePartOfAnotherShardFailsTheSumsAgainstTheUnshardedGenerator()
    {
        PackAll();
        var twice = runs.Shards[1] with
        {
            Printed = runs.Shards[1].Printed.Replace("shard: 1/3", "shard: 2/3", StringComparison.Ordinal),
        };
        foreach (var slot in OracleArtifacts.Slots)
        {
            artifacts.Remove(slot, 2);
            artifacts.Pack(slot, 2, twice, runs.Records(twice));
        }

        var jit = artifacts.Jit(artifacts.WholeGen, out _);
        var aot = artifacts.Aot(artifacts.WholeGen, out _);

        foreach (var name in new[] { "chains", "interceptors", "records" })
        {
            GateAssert.Names(jit, $"the {name} of the shards sum to ");
            GateAssert.Names(aot, $"the {name} of the shards sum to ");
        }
    }

    [Fact]
    public void ShardsWithoutTheGenFileOfTheUnshardedGeneratorFail()
    {
        PackAll();

        var jit = artifacts.Jit(null, out _);
        var aot = artifacts.Aot(null, out _);
        var absent = artifacts.Jit(artifacts.WholeGen + ".none", out _);

        GateAssert.Names(jit, "the gate needs the gen file of the unsharded generator");
        GateAssert.Names(aot, "the gate needs the gen file of the unsharded generator");
        GateAssert.Names(absent, "the gen file of the unsharded generator is missing");
    }

    [Fact]
    public void TheOutputOfAShardIsNotTakenForTheOutputOfTheUnshardedGenerator()
    {
        PackAll();
        artifacts.Whole(runs.Shards[0]);

        var jit = artifacts.Jit(artifacts.WholeGen, out _);

        GateAssert.Names(jit, "is the output of a shard, not of the unsharded generator");
    }

    [Fact]
    public void ShardsOfTwoDifferentCountsFail()
    {
        PackAll();
        var other = OracleGeneratorRun.Shard(3, 4);
        artifacts.Remove(OracleArtifacts.JitOn, 2);
        artifacts.Pack(OracleArtifacts.JitOn, 2, other, runs.Records(other));

        var jit = artifacts.Jit(artifacts.WholeGen, out _);

        GateAssert.Names(jit, "the artifacts disagree on the number of shards (3, 4)");
    }

    [Fact]
    public void AShardWhoseOutputLacksARecordIsNamed()
    {
        PackAll();
        var records = runs.Records(runs.Shards[1]);
        artifacts.Remove(OracleArtifacts.JitOn, 1);
        artifacts.Pack(OracleArtifacts.JitOn, 1, runs.Shards[1], records.Skip(1).ToList());

        var jit = artifacts.Jit(artifacts.WholeGen, out _);

        GateAssert.Names(jit, $"shard 1/3: oracle-jit/on: the output holds {records.Count - 1} records");
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(" \tresult")]
    [InlineData("truncated")]
    [InlineData("truncated\t")]
    public void ALineWithoutARecordIdAndResultCannotStandForARecord(string line)
    {
        var records = runs.Records(runs.Shards[1]).ToArray();
        records[0] = line;
        PackAllWith(1, records);

        var jit = artifacts.Jit(artifacts.WholeGen, out _);
        var aot = artifacts.Aot(artifacts.WholeGen, out _);

        const string named = "shard 1/3: oracle-jit/on: output line 1 holds no record id with a result";
        GateAssert.Names(jit, named);
        GateAssert.Names(aot, named);
    }

    [Theory]
    [InlineData("")]
    [InlineData("extra\tresult")]
    public void AnExtraOutputLineFailsTheRecordCount(string line)
    {
        var records = runs.Records(runs.Shards[1]);
        PackAllWith(1, [.. records, line]);

        var jit = artifacts.Jit(artifacts.WholeGen, out _);
        var aot = artifacts.Aot(artifacts.WholeGen, out _);

        GateAssert.Names(jit, $"the output holds {records.Count + 1} records");
        GateAssert.Names(aot, $"the output holds {records.Count + 1} records");
    }

    [Fact]
    public void AnUnshardedRunPackedWithoutAShardPassesAgainstItsOwnLine()
    {
        artifacts.Whole(runs.Whole);
        artifacts.Pack(OracleArtifacts.JitOn, 0, runs.Whole, runs.Records(runs.Whole));

        var jit = artifacts.Jit(artifacts.WholeGen, out var published);

        Assert.Null(jit);
        GateAssert.Names(published, "shards: 1");
    }

    [Fact]
    public void PackRecordsTheShardOfTheGeneratorOutputAndNoneForTheWholeProgram()
    {
        artifacts.Pack(OracleArtifacts.JitOn, 1, runs.Shards[1], runs.Records(runs.Shards[1]));
        artifacts.Pack(OracleArtifacts.JitOn, 0, runs.Whole, runs.Records(runs.Whole));

        var packed = LoadedArtifact.ReadAll(artifacts.Root);

        var facts = packed.ToDictionary(a => a.Name, a => a.Fact(OracleArtifacts.ShardFact));
        Assert.Equal("1/3", facts[OracleShardArtifacts.Folder(OracleArtifacts.JitOn, 1)]);
        Assert.Null(facts[OracleShardArtifacts.Folder(OracleArtifacts.JitOn, 0)]);
    }

    [Fact]
    public void TheJitGateIsACommandThatRefusesAnArgumentListOfTheWrongSize()
    {
        using var error = new StringWriter();

        var code = Commands.Run(["oracle-gate"], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), "usage: oracle-gate");
    }

    [Fact]
    public void TheJitGateCommandPassesOnEveryShardOfASuccessfulRun()
    {
        PackAll();
        using var output = new StringWriter();

        var code = JitGate(output, "success").Run(JitArguments());

        Assert.Equal(0, code);
        GateAssert.Names(output.ToString(), "every shard is present and their counts add up to the whole program");
    }

    [Theory]
    [InlineData("failure")]
    [InlineData("cancelled")]
    [InlineData("skipped")]
    public void TheJitGateCommandRefusesALegThatDidNotSucceed(string result)
    {
        PackAll();
        using var output = new StringWriter();

        var failure = Assert.Throws<ToolFailure>(() => JitGate(output, result).Run(JitArguments()));

        GateAssert.Names(failure.Message, $"oracle-leg: {result}");
    }

    [Fact]
    public void TheJitGateCommandRefusesAnOutputAlteredAfterItWasPacked()
    {
        PackAll();
        var packed = LoadedArtifact.ReadAll(Path.Join(artifacts.Root, OracleArtifacts.Jit))[0];
        var path = packed.PathOf(OracleArtifacts.Output);
        File.WriteAllText(path, File.ReadAllText(path).Replace("\tresult", "\tRESULT", StringComparison.Ordinal));
        using var output = new StringWriter();

        var failure = Assert.Throws<ToolFailure>(() => JitGate(output, "success").Run(JitArguments()));

        GateAssert.Names(failure.Message, "was altered after it was packed");
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }

    private static OracleGateCommand JitGate(StringWriter output, string leg)
    {
        var variables = new Dictionary<string, string>
        {
            ["GITHUB_SHA"] = OracleShardArtifacts.Commit,
            ["NEEDS"] = $$$"""{"oracle-leg":{"result":"{{{leg}}}"}}""",
        };
        return new OracleGateCommand(new ToolContext(output, name => variables.GetValueOrDefault(name)));
    }

    private string[] JitArguments()
    {
        var folder = Path.Join(artifacts.Root, OracleArtifacts.Jit);
        return [OracleShardArtifacts.Channel, folder, artifacts.WholeGen, artifacts.WholeIds];
    }

    private void PackAll()
    {
        PackAllWith(-1, []);
    }

    private void PackAllWith(int replaced, IReadOnlyList<string> output)
    {
        artifacts.Whole(runs.Whole);
        for (var shard = 0; shard < runs.Shards.Count; shard++)
        {
            var records = shard == replaced ? output : runs.Records(runs.Shards[shard]);
            foreach (var slot in OracleArtifacts.Slots)
            {
                artifacts.Pack(slot, shard, runs.Shards[shard], records);
            }
        }
    }
}
