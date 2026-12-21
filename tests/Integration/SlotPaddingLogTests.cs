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
        var padded = result.GeneratedFiles.Any(file => file.Contains("_pad", StringComparison.Ordinal));
        var logged = result.ErrorLog.Length > 0;
        var unreferenced = result.ErrorLog.Contains("CS0649", StringComparison.Ordinal)
            || result.ErrorLog.Contains("CS0169", StringComparison.Ordinal);
        Assert.True(padded, "no generated file holds the slot padding");
        Assert.True(logged, "the error log is empty");
        Assert.False(unreferenced, "the error log holds a result for the slot padding");
    }
}
