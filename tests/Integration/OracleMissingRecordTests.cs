using System;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

[Collection(nameof(WholeCorpusCollection))]
public sealed class OracleMissingRecordTests
{
    [Fact]
    public void ABlankLineCannotReplaceAnUnshardedOracleRecord()
    {
        using var artifacts = new OracleShardArtifacts();
        var run = OracleGeneratorRun.With();

        Assert.Equal(0, run.Code);
        Assert.Null(OracleShardLine.Read(run.Printed));

        // Of a record the gates read its line and its id, so a short stand-in serves: the real records of the whole
        // program, packed and read back, need more memory than a test shard on a CI runner has.
        var records = run.Recorded.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(id => id + "\toutcomes\tcalls").ToArray();

        Assert.Equal(OracleCounts.Records(OracleCounts.LastLine(run.Printed)), records.Length);
        Assert.True(records.Length > 1);

        records[records.Length / 2] = string.Empty;

        artifacts.Whole(run);
        foreach (var slot in OracleArtifacts.Slots)
        {
            artifacts.Pack(slot, 0, run, records);
        }

        var jit = artifacts.Jit(artifacts.WholeGen, out var jitReport);
        var aot = artifacts.Aot(null, out var aotReport);

        Assert.True(
            jit is not null && aot is not null,
            $"JIT accepted missing coverage: {jitReport}\n" +
            $"AOT accepted missing coverage: {aotReport}");

        var blank = $"output line {records.Length / 2 + 1} holds no record id with a result";
        GateAssert.Names(jit, blank);
        GateAssert.Names(aot, blank);
    }
}
