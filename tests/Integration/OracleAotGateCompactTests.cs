using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The default and the compact NativeAOT builds: each is compared with itself and each saw its own System.Linq.
public sealed class OracleAotGateCompactTests : IDisposable
{
    private readonly OracleArtifactFixture artifacts = new();

    [Theory]
    [InlineData(OracleArtifactFixture.JitOn, "True", "False")]
    [InlineData(OracleArtifactFixture.AotOff, "True", "False")]
    [InlineData(OracleArtifactFixture.AotOn, "True", "False")]
    [InlineData(OracleArtifactFixture.CompactOff, "False", "True")]
    [InlineData(OracleArtifactFixture.CompactOn, "False", "True")]
    public void ARunThatSawTheOtherSystemLinqIsNamed(string slot, string seen, string expected)
    {
        artifacts.Edit(slot, m => OracleArtifactFixture.WithFact(m, "size_optimized", seen));

        var (_, failure) = artifacts.Attempt();

        var named = $"{slot}: the run saw System.Linq.Enumerable.IsSizeOptimized={seen}, expected {expected}";
        GateAssert.Names(failure, named);
    }

    [Fact]
    public void ACompactOnOutputThatDiffersFromTheCompactOffOutputIsNamed()
    {
        var records = OracleArtifactFixture.Records(OracleArtifactFixture.CompactOn).ToArray();
        records[2] = "chain2\tchanged";
        artifacts.Write(OracleArtifactFixture.CompactOn, "output.txt", string.Join('\n', records) + "\n");

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "with the compact System.Linq, NativeAOT on differs from NativeAOT off");
        GateAssert.Names(failure, "aot compact on: chain2\\tchanged");
        GateAssert.NamesNot(failure, "differs from JIT on");
    }

    [Fact]
    public void CompactOutputsThatEqualTheDefaultOnesFailTheGate()
    {
        var same = string.Join('\n', OracleArtifactFixture.Lines) + "\n";
        artifacts.Write(OracleArtifactFixture.CompactOff, "output.txt", same);
        artifacts.Write(OracleArtifactFixture.CompactOn, "output.txt", same);

        var (published, failure) = artifacts.Attempt();

        GateAssert.Names(failure, "the compact one was not in effect");
        GateAssert.NamesNot(published, "identical to JIT on");
    }

    [Fact]
    public void ThePassingGateStatesHowManyRecordsTheTwoBuildsPrintDifferently()
    {
        var (published, failure) = artifacts.Attempt();

        Assert.Null(failure);
        var differ = $"{OracleArtifactFixture.Lines.Count} records differ from the default build";
        GateAssert.Names(published, differ);
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }
}
