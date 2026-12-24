using System;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleMissingRecordTests
{
    [Fact]
    public void ABlankLineCannotReplaceAnUnshardedOracleRecord()
    {
        using var artifacts = new OracleShardArtifacts();
        var run = OracleGeneratorRun.With();

        Assert.Equal(0, run.Code);
        Assert.Null(OracleShardLine.Read(run.Printed));

        var records = OracleRecords.Off.Values.ToArray();

        Assert.Equal(DefaultOracle.Program.Records, records.Length);
        Assert.True(records.Length > 1);
        Assert.All(records, record =>
            Assert.Equal(3, record.Split('\t').Length));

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
    }
}
