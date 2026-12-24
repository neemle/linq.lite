using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RootAllocationTests
{
    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true")]
    public void AChainOverAGeneratedRootNeverAllocatesMoreThanSystemLinqAndNothingWhenItAnswers(
        string configuration,
        string tiering)
    {
        var result = AllocationConsumer.Run(RootAllocationPrograms.Source(), configuration, tiering);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(RootAllocationPrograms.Rows.Length + RootAllocationPrograms.GenericRows, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        AssertNone(rows.Where(row => Bytes(row[1]) > Bytes(row[2])));
        AssertNone(rows.Where(row => row[0].EndsWith("answers", StringComparison.Ordinal) && row[3] == "answered"
            && Bytes(row[1]) != 0));
    }

    private static void AssertNone(IEnumerable<string[]> rows)
    {
        var over = rows.Select(row => string.Join('|', row)).ToList();

        Assert.True(over.Count == 0, over.Count + " rows: " + string.Join(Environment.NewLine, over.Take(20)));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
