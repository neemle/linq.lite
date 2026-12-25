using System.Collections.Immutable;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

internal static class Samples
{
    public static IReadOnlyDictionary<string, ImmutableArray<FoundSite>> Scan()
    {
        var result = Harness.Image([AllocSitePrograms.Source]);
        Assert.Empty(result.Diagnostics);
        return AllocationScanner.ScanMethods(result.Bytes, AllocSitePrograms.Space, AllocSitePrograms.Cases);
    }
}
