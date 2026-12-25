using System.Globalization;
using LinqLite.Emit;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleSharingTests
{
    private const int Count = 16;

    public static TheoryData<RootKind, int> Parts =>
    [
        .. from root in new[] { RootKind.Array, RootKind.List }
            from part in Enumerable.Range(0, Count)
            select new TheoryDataRow<RootKind, int>(root, part)
                .WithTrait(TestListing.TurnTrait, part.ToString(CultureInfo.InvariantCulture)),
    ];

    // One case for each root outgrows a CI job, so a shape key, which names its root, picks one compilation of each.
    [Theory]
    [MemberData(nameof(Parts))]
    public void TheOracleProgramDeclaresEachSharedPartOnceAndLocatesEveryReportedLinkOnce(RootKind root, int part)
    {
        var source = DefaultOracle.Shapes([root], new ShardSpec(part, Count));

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
