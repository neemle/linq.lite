using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleRecordIdentityTests(OracleShardRuns runs) : IClassFixture<OracleShardRuns>, IDisposable
{
    private const string Unknown = "NotAChainOfTheOracle";

    private readonly OracleShardArtifacts artifacts = new();

    [Fact]
    public void ARecordTheUnshardedGeneratorDoesNotNameCannotStandForOneItNames()
    {
        var records = runs.Records(runs.Shards[1]).ToArray();
        var lost = records[0].Split('\t')[0];
        records[0] = Unknown + "\tresult";
        PackAll(1, records, records);

        var jit = artifacts.Jit(artifacts.WholeGen, out _);
        var aot = artifacts.Aot(artifacts.WholeGen, out _);

        var missing = $"1 records of the unsharded generator are in no output, the first is {lost}";
        var extra = $"1 records of the outputs are unknown to the unsharded generator, the first is {Unknown}";
        foreach (var failure in new[] { jit, aot })
        {
            GateAssert.Names(failure, missing);
            GateAssert.Names(failure, extra);
        }
    }

    [Theory]
    [InlineData("\tresult", "\tres")]
    [InlineData("\tresult", "\tresult ")]
    public void AnOutputLineThatDiffersFromTheGeneratorOffOutputFailsTheJitGate(string whole, string cut)
    {
        var off = runs.Records(runs.Shards[1]);
        var records = off.ToArray();
        var id = records[^1].Split('\t')[0];
        records[^1] = records[^1].Replace(whole, cut, StringComparison.Ordinal);
        PackAll(1, records, off);

        var jit = artifacts.Jit(artifacts.WholeGen, out var published);

        GateAssert.Names(jit, $"shard 1/3: oracle-jit/on: JIT on differs from JIT off: first differing record {id}");
        Assert.Empty(published);
    }

    [Fact]
    public void TheRecordIdFileOfTheUnshardedGeneratorMustBeThere()
    {
        PackAll(-1, [], []);
        File.Delete(artifacts.WholeIds);

        var jit = artifacts.Jit(artifacts.WholeGen, out _);
        var aot = artifacts.Aot(artifacts.WholeGen, out _);

        GateAssert.Names(jit, "the record id file of the unsharded generator is missing");
        GateAssert.Names(aot, "the record id file of the unsharded generator is missing");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARecordIdFileThatDoesNotHoldTheRecordsOfTheWholeRunIsRefused(bool repeated)
    {
        PackAll(-1, [], []);
        var ids = File.ReadAllLines(artifacts.WholeIds);
        string[] changed = repeated ? [.. ids.SkipLast(1), ids[0]] : ids[..^1];
        File.WriteAllLines(artifacts.WholeIds, changed);

        var jit = artifacts.Jit(artifacts.WholeGen, out _);

        var held = $"holds {changed.Length} record ids, {ids.Length - 1} of them distinct";
        GateAssert.Names(jit, $"{held}, the unsharded generator printed {ids.Length} records");
    }

    [Fact]
    public void AShardCountAboveTheJobsOfAMatrixIsRefusedByBothGates()
    {
        var huge = runs.Shards[1] with
        {
            Printed = runs.Shards[1].Printed.Replace("shard: 1/3", "shard: 1/2000000000", StringComparison.Ordinal),
        };
        artifacts.Whole(runs.Whole);
        foreach (var slot in OracleArtifacts.Slots)
        {
            artifacts.Pack(slot, 1, huge, runs.Records(huge));
        }

        var jit = artifacts.Jit(artifacts.WholeGen, out _);
        var aot = artifacts.Aot(artifacts.WholeGen, out _);

        const string named = "declares more than 256 shards";
        GateAssert.Names(jit, named);
        GateAssert.Names(aot, named);
    }

    [Theory]
    [InlineData("oracle-gate", 3)]
    [InlineData("oracle-aot-gate", 3)]
    public void AGateGivenTheGenFileWithoutTheRecordIdFileIsUsage(string name, int count)
    {
        using var error = new StringWriter();

        var code = Commands.Run([name, .. Enumerable.Repeat("x", count)], error);

        Assert.Equal(1, code);
        GateAssert.Names(error.ToString(), $"usage: {name}");
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }

    private void PackAll(int replaced, IReadOnlyList<string> output, IReadOnlyList<string> off)
    {
        artifacts.Whole(runs.Whole);
        for (var shard = 0; shard < runs.Shards.Count; shard++)
        {
            var own = runs.Records(runs.Shards[shard]);
            var (on, reference) = shard == replaced ? (output, off) : (own, own);
            foreach (var slot in OracleArtifacts.Slots)
            {
                artifacts.Pack(slot, shard, runs.Shards[shard], on, reference);
            }
        }
    }
}
