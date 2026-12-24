using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleSharingTests
{
    [Fact]
    public void TheOracleProgramDeclaresEachSharedPartOnceAndLocatesEveryReportedLinkOnce()
    {
        var source = DefaultOracle.Program.Source;

        // Sharing is a property of one compilation, so this takes the whole program; it holds the gate of the parts,
        // because it and a part compilation at the same time exhaust the memory of a CI runner.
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
