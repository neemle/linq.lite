using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WindowAllocationTests
{
    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AWindowChainNeverAllocatesMoreThanSystemLinqAndNothingWhenItAnswersWithoutACollection(
        string configuration,
        string tiering)
    {
        string[] properties = [configuration, tiering];
        var (_, source) = WindowAllocationPrograms.Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        var expected = (2 * WindowAllocationPrograms.Chains.Length * WindowAllocationPrograms.Terminals.Length) + 7;
        Assert.Equal(expected, rows.Length);
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        var unsettled = configuration.EndsWith("Debug", StringComparison.Ordinal)
            || tiering.EndsWith("true", StringComparison.Ordinal);
        AssertNone(rows.Where(row => Bytes(row[1]) > Bytes(row[2]) + (unsettled && row[3] != "answered" ? 224 : 0)));
        AssertNone(rows.Where(row => row[0].EndsWith("answers", StringComparison.Ordinal) && row[3] == "answered"
            && Bytes(row[1]) != 0));
    }

    // Until its caller is compiled optimised an interceptor is a frame of its own, so a raised exception may record a
    // longer trace than System.Linq's: one growth step of 224 bytes.
    private static void AssertNone(IEnumerable<string[]> rows)
    {
        var over = rows.Select(row => string.Join('|', row)).ToList();

        Assert.True(over.Count == 0, over.Count + " rows: " + string.Join(Environment.NewLine, over.Take(20)));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
