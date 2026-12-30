using Xunit;

namespace LinqLite.Integration.Tests;

// Every build of the NativeAOT gate saw the System.Linq the package sets.
public sealed class OracleAotGateSwitchTests : IDisposable
{
    private readonly OracleArtifactFixture artifacts = new();

    [Theory]
    [InlineData(OracleArtifactFixture.JitOn)]
    [InlineData(OracleArtifactFixture.AotOff)]
    [InlineData(OracleArtifactFixture.AotOn)]
    public void ARunThatSawTheOtherSystemLinqIsNamed(string slot)
    {
        artifacts.Edit(slot, m => OracleArtifactFixture.WithFact(m, "size_optimized", "True"));

        var (_, failure) = artifacts.Attempt();

        GateAssert.Names(failure, $"{slot}: the run saw System.Linq.Enumerable.IsSizeOptimized=True, expected False");
    }

    public void Dispose()
    {
        artifacts.Dispose();
    }
}
