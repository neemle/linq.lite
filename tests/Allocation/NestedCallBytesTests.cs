using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NestedCallBytesTests
{
    [Theory]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(false, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData(true, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(true, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void ACallOfTheSameSiteInsideAnArgumentGivesTheResultAndAtMostTheBytesOfSystemLinq(
        bool generic,
        params string[] properties)
    {
        var expected = NestedCallProgram.Shapes.Length * NestedCallProgram.Terminals.Length;
        Compared(NestedCallProgram.Source(generic), expected, properties);
    }

    [Theory]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(false, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData(true, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(true, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void ANestedCallBehindNoOpCountsAllocatesAtMostTheBytesOfSystemLinq(
        bool generic,
        params string[] properties) =>
        Compared(NestedCountProgram.Source(generic), NestedCountProgram.Rows, properties);

    private static void Compared(string source, int expected, string[] properties)
    {
        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(expected, rows.Length);
        var wrong = rows.Where(row => row[1] != "True").Select(row => string.Join(' ', row));
        Assert.True(!wrong.Any(), string.Join(Environment.NewLine, wrong));
        var over = rows.Where(row => Bytes(row[2]) > Bytes(row[3])).Select(row => string.Join(' ', row));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);
}
