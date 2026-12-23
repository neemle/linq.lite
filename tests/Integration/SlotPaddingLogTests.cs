using System.Text.Json;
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
    public void TheErrorLogOfAConsumerHoldsOnlyResultsOfTheGeneratorReport()
    {
        var result = ConsumerBuild.Run(Program);

        Assert.True(result.ExitCode == 0, result.BuildLog);
        var padded = result.GeneratedFiles.Any(file => file.Contains("_pad", StringComparison.Ordinal));
        var rules = Rules(result.ErrorLog);
        Assert.True(padded, "no generated file holds the slot padding");
        Assert.NotEmpty(rules);
        var foreign = rules.Where(rule => !rule.StartsWith("LQL", StringComparison.Ordinal)).Distinct().ToList();
        Assert.True(foreign.Count == 0, "the error log holds results of " + string.Join(", ", foreign));
    }

    private static List<string> Rules(string log)
    {
        using var document = JsonDocument.Parse(log);
        return
        [
            .. document.RootElement.GetProperty("runs").EnumerateArray()
                .SelectMany(run => run.GetProperty("results").EnumerateArray())
                .Select(result => result.GetProperty("ruleId").GetString()!),
        ];
    }
}
