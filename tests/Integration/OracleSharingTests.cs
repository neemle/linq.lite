using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleSharingTests
{
    // A shape key names its root, so the shapes of one root share nothing with the other's: one compilation for each,
    // which holds the gate of the parts, because it and a part compilation at once exhaust the memory of a CI runner.
    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void TheOracleProgramDeclaresEachSharedPartOnceAndLocatesEveryReportedLinkOnce(RootKind root)
    {
        var source = DefaultOracle.Shapes([root]);

        lock (OracleParts.Gate)
        {
            var run = Harness.ReportDiscardingOutput(source);

            Assert.Empty(run.Result.Diagnostics);
            Assert.Null(run.Result.Failure);
            var shared = GeneratedShapes.SharedParts(run.Result.GeneratedSources).ToList();
            Assert.NotEmpty(shared);
            Assert.Equal(shared.Count, shared.Distinct(StringComparer.Ordinal).Count());
            var reported = GeneratedShapes.ReportedLocations(source, run);
            Assert.NotEmpty(reported);
            Assert.Equal(reported, GeneratedShapes.Locations(run.Result.GeneratedSources));
        }
    }
}
