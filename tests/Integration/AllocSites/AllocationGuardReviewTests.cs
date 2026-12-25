using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocationGuardReviewTests
{
    [Fact]
    public void AMethodReachedUnderTwoGuardsIsOneFindingPerGuardAndNeitherTakesTheOther()
    {
        const string source = """
            using System;

            namespace Samples
            {
                public sealed class Cache
                {
                    public Entry? Value;
                }

                public sealed class Entry { }

                public static class Cases
                {
                    public static void Refresh(Cache cache, bool forceRefresh)
                    {
                        if (cache.Value is null)
                            GC.KeepAlive(CreateEntry());

                        if (forceRefresh)
                            GC.KeepAlive(CreateEntry());
                    }

                    private static Entry CreateEntry() => new Entry();
                }
            }

            public static class Program
            {
                public static void Main() { }
            }
            """;

        var image = Harness.Image([source]);
        Assert.Empty(image.Diagnostics);

        var result = AllocationScanner.ScanMethods(image.Bytes, "Samples", "Cases");

        var guards = result["Refresh"]
            .Where(site => site.What.Subject == SubjectNames.OtherGenerated)
            .Select(site => site.How.Guard);
        Assert.Equal(
            [Guard.Null(GuardOrigin.InstanceField, true), Guard.Value],
            guards.OrderBy(guard => guard.Kind));
    }
}
