using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

// The throws of generated chains against the same System.Linq calls of the same run, driven by rows: in the first
// throw of a fresh process and in later ones, at every catch depth of the sweep, the chain throws the same exception
// after the same lambda calls, allocates no more and its trace at the catch has no more frames.
internal static class ThrowComparison
{
    private const string Attribute = "[InterceptsLocation(";

    private const int Shown = 80;

    public static void Holds(IReadOnlyList<ThrowRow> rows, params string[] properties)
    {
        var result = AllocationConsumer.Run(ThrowProgram.Source(rows), properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(rows.Sum(row => row.Links), result.GeneratedFiles.Sum(text => text.Split(Attribute).Length - 1));
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Empty(lines.Where(parts => parts[0] == "FAILED").Select(parts => string.Join(' ', parts)));
        var first = First(rows, lines);
        var later = Later(rows, lines);
        var over = first.Concat(later).Where(pair => !pair.Holds).Select(pair => pair.ToString()).ToList();
        Assert.True(over.Count == 0, over.Count + " over (bytes frames exception, generated/System.Linq):"
            + Environment.NewLine + string.Join(Environment.NewLine, over.Take(Shown)));
    }

    private static List<ThrowPair> First(IReadOnlyList<ThrowRow> rows, string[][] lines)
    {
        var sides = lines.Where(parts => parts[0] == "F")
            .GroupBy(parts => (parts[1], parts[2]), parts => ThrowReading.Of(parts, 3))
            .ToDictionary(side => side.Key, ThrowReading.Least);
        Assert.Equal(rows.Count * 2, sides.Count);
        return
        [
            .. Enumerable.Range(0, rows.Count).Select(index =>
            {
                var row = index.ToString(CultureInfo.InvariantCulture);
                return new ThrowPair(
                    rows[index].Name + " first",
                    sides[(row, "generated")],
                    sides[(row, "linq")]);
            }),
        ];
    }

    private static List<ThrowPair> Later(IReadOnlyList<ThrowRow> rows, string[][] lines)
    {
        var later = lines.Where(parts => parts[0] == "L").ToArray();
        Assert.Equal(rows.Count * ThrowProgram.Depths, later.Length);
        return
        [
            .. later.Select(parts => new ThrowPair(
                rows[int.Parse(parts[1], CultureInfo.InvariantCulture)].Name + " depth " + parts[2],
                ThrowReading.Of(parts, 3),
                ThrowReading.Of(parts, 6))),
        ];
    }
}
