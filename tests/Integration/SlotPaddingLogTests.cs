using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SlotPaddingLogTests
{
    private const string Program = """
        using System.Collections.Generic;

        int[] a = [1, 2, 3, 4, 5];
        Console.WriteLine(a.Where(x => x % 2 == 1).Select(x => x * 3).Sum());
        Console.WriteLine(Site.Count(new List<string> { "a", "bb", "ccc" }));

        static class Site
        {
            public static int Count<T>(List<T> items) => items.Select(x => x).Where(x => x != null).Count();
        }
        """;

    [Fact]
    public void TheErrorLogOfAConsumerHoldsNoCompilerResultOfTheGeneratedSlotPadding()
    {
        var result = ConsumerBuild.Run(Program);

        Assert.True(result.ExitCode == 0, result.BuildLog);
        Assert.Contains("_pad", string.Concat(result.GeneratedFiles), StringComparison.Ordinal);
        Assert.NotEmpty(result.ErrorLog);
        Assert.DoesNotContain("CS0649", result.ErrorLog, StringComparison.Ordinal);
        Assert.DoesNotContain("CS0169", result.ErrorLog, StringComparison.Ordinal);
    }
}
