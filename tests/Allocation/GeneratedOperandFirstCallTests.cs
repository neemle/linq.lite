// A Concat of a Range or Repeat behind an empty query: at most 48 bytes over System.Linq once, on the first call.
using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratedOperandFirstCallTests
{
    private const int Allowance = 48;

    private const string Row = """
        static class Row@ROW@
        {
            static int[] Generated(int[] items, Func<int, bool> p) =>
                items.Where(p).Concat(Enumerable.@ROOT@(1, 3)).ToArray();

            static int[] Linq(int[] items, Func<int, bool> p, Func<int, int, IEnumerable<int>> operand) =>
                Enumerable.ToArray(Enumerable.Concat(Enumerable.Where(items, p), operand(1, 3)));

            public static void Run(string name, bool print)
            {
                var items = new int[0];
                Func<int, bool> p = x => x > 0;
                Func<int, int, IEnumerable<int>> operand = Enumerable.@ROOT@;
                var first = Cost.Of(() => _ = Generated(items, p));
                var firstLinq = Cost.Of(() => _ = Linq(items, p, operand));
                var again = Cost.Of(() => _ = Generated(items, p));
                var againLinq = Cost.Of(() => _ = Linq(items, p, operand));
                if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq));
            }
        }

        """;

    private static readonly string[] Roots = ["Range", "Repeat"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false")]
    public void TheRebuiltOperandCostsNoMoreThanTheAllowanceAndOnlyOnce(params string[] properties)
    {
        var rows = Roots.Select((root, index) => Row
            .Replace("@ROW@", index.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
            .Replace("@ROOT@", root, StringComparison.Ordinal)).ToList();

        var result = AllocationConsumer.Run(SegmentedRowProcesses.Program(Roots, rows), properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Contains(result.GeneratedFiles, text => text.Contains(".Handed()", StringComparison.Ordinal));
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(Roots.Length * SegmentedRowProcesses.FreshProcesses, lines.Length);
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.All(lines, parts =>
        {
            var bytes = parts.Skip(1).Select(text => long.Parse(text, CultureInfo.InvariantCulture)).ToArray();
            Assert.True(bytes[0] <= bytes[1] + Allowance, string.Join('|', parts));
            Assert.True(bytes[2] <= bytes[3], string.Join('|', parts));
        });
    }
}
