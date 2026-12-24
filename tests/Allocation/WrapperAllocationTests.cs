using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WrapperAllocationTests
{
    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AnAppendOrPrependChainNeverAllocatesMoreThanItsReference(string configuration, string tiering)
    {
        var (count, source) = WrapperAllocationPrograms.Source();

        var rows = Lines(source, count, configuration, tiering);

        Assert.Equal(count, rows.Length);
        AssertNone(rows.Where(row => row[3] != row[4]));
        AssertNone(rows.Where(row => Thrown(row[0]) != row[3]));
        AssertNone(rows.Where(row => Bytes(row[1]) > Bytes(row[2]) + Deeper(configuration, row[0])));
        AssertNone(rows.Where(row => row[0].EndsWith("answers", StringComparison.Ordinal) && Bytes(row[1]) != 0));
        AssertNone(rows.Where(row => row[0].EndsWith("exact", StringComparison.Ordinal) && row[1] != row[2]));
    }

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false")]
    public void TheFirstCallOfAnAppendOrPrependChainAllocatesNoMoreThanTheSameSystemLinqCall(
        string configuration,
        string tiering)
    {
        var (names, source) = WrapperFirstCallPrograms.Source();

        var lines = Lines(source, 0, configuration, tiering);

        Assert.Equal(names.Count * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var least = lines.GroupBy(parts => parts[0]).ToDictionary(row => row.Key, Least);
        Assert.Equal(names.Count, least.Count);
        var over = new List<string>();
        foreach (var name in names.Where(name => name.EndsWith(
            WrapperFirstCallPrograms.GeneratedFirst, StringComparison.Ordinal)))
        {
            var shape = name[..^WrapperFirstCallPrograms.GeneratedFirst.Length];
            var generated = least[name];
            var linq = least[shape + WrapperFirstCallPrograms.LinqFirst];
            Compare(over, shape + "first call", generated[0], linq[1]);
            Compare(over, shape + "next call, generated first", generated[2], generated[3]);
            Compare(over, shape + "next call, System.Linq first", linq[2], linq[3]);
        }

        Assert.True(over.Count == 0, over.Count + " over: " + string.Join(Environment.NewLine, over.Take(40)));
    }

    // Without optimisation an interceptor is a frame of its own, so a raised exception may record a longer trace.
    private static long Deeper(string configuration, string name) =>
        configuration.EndsWith("Debug", StringComparison.Ordinal) && name.EndsWith("throws", StringComparison.Ordinal)
            ? 224
            : 0;

    // The outcome the name of a row promises: a null source or delegate, a sum past int, or an answer.
    private static string Thrown(string name) => !name.EndsWith("throws", StringComparison.Ordinal) ? "answered"
        : name.StartsWith("Large", StringComparison.Ordinal) ? nameof(OverflowException)
        : nameof(ArgumentNullException);

    private static string[][] Lines(string source, int sites, string configuration, string tiering)
    {
        var result = AllocationConsumer.Run(source, configuration, tiering);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        Assert.True(result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1) >= sites * 2);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        return lines;
    }

    private static long[] Least(IEnumerable<string[]> runs) => runs
        .Select(parts => parts.Skip(1).Select(Bytes).ToArray())
        .Aggregate((least, run) => [.. least.Zip(run, Math.Min)]);

    private static void Compare(List<string> over, string label, long generated, long linq)
    {
        if (generated > linq)
        {
            over.Add(label + " " + generated + "/" + linq);
        }
    }

    private static void AssertNone(IEnumerable<string[]> rows)
    {
        var over = rows.Select(row => string.Join('|', row)).ToList();

        Assert.True(over.Count == 0, over.Count + " rows: " + string.Join(Environment.NewLine, over.Take(20)));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
