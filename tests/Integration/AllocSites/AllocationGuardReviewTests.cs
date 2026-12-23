using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AllocationGuardReviewTests
{
    [Fact]
    public void Refresh_path_does_not_inherit_the_cache_miss_guard()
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

        var result = AllocationScanner.ScanMethods(
            image.Bytes, new CompilationTypeFacts(image.Output), "Samples", "Cases");

        var creation = Assert.Single(
            result["Refresh"].Sites,
            site => site.Site.Kind == SiteKind.Creation
                && site.Site.Category == TypeCategory.Generated);

        Assert.NotEqual(GuardKind.NullTest, creation.Flags.Guard.Kind);
    }
}
