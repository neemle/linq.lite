using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleSharingTests
{
    [Fact]
    public void TheOracleProgramDeclaresEachSharedPartOnceAndLocatesEveryReportedLinkOnce()
    {
        var source = DefaultOracle.Program.Source;

        var run = Harness.Report(source);

        Assert.Empty(run.Result.Diagnostics);
        Assert.Null(run.Result.Failure);
        var shared = run.Result.GeneratedSources
            .Where(text => !GeneratedShapes.KeepsItsSlotInTheType(text))
            .Select(GeneratedShapes.SharedPart)
            .ToList();
        Assert.NotEmpty(shared);
        Assert.Equal(shared.Count, shared.Distinct(StringComparer.Ordinal).Count());
        var reported = GeneratedShapes.ReportedLocations(source, run);
        Assert.NotEmpty(reported);
        Assert.Equal(reported, GeneratedShapes.Locations(run.Result.GeneratedSources));
    }
}
