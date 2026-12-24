using System;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The differential of one variant of the AOT smoke. A line that starts with "literal|" raises with a text the
// generated code carries, so its last field, the message, is not compared; its type and ParamName are. The first
// line says which System.Linq the binary runs.
internal static class AotSmokeOutput
{
    private const string Literal = "literal|";

    private const string Switch = "IsSizeOptimized=";

    public static int Require(string variant, string off, string on)
    {
        var expected = Compared(off);
        var actual = Compared(on);
        if (expected.Length == 0)
        {
            throw new ToolFailure($"aot-smoke: {variant}: the generator-off binary printed nothing");
        }

        for (var at = 0; at < Math.Max(expected.Length, actual.Length); at++)
        {
            var before = expected.ElementAtOrDefault(at);
            var after = actual.ElementAtOrDefault(at);
            if (before != after)
            {
                throw new ToolFailure(
                    $"aot-smoke: {variant}: line {at + 1} differs; generator off: {before.Safe()}; "
                    + $"generator on: {after.Safe()}");
            }
        }

        return expected.Length;
    }

    public static void Mode(string variant, string output, bool sizeOptimized)
    {
        var first = Compared(output).FirstOrDefault();
        var expected = Switch + sizeOptimized;
        if (first != expected)
        {
            throw new ToolFailure(
                $"aot-smoke: {variant}: expected the first line {expected}, printed {first.Safe()}");
        }
    }

    // Two variants whose rows are the same: the property that sets them apart did not reach the publish.
    public static void Differ(string plain, string changed, string property)
    {
        if (Rows(plain).SequenceEqual(Rows(changed)))
        {
            throw new ToolFailure(
                $"aot-smoke: two variants printed the same rows: {property} did not reach the publish");
        }
    }

    private static string[] Rows(string output) =>
        output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith(Switch, StringComparison.Ordinal))
            .ToArray();

    private static string[] Compared(string output) => output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.StartsWith(Literal, StringComparison.Ordinal) ? line[..line.LastIndexOf('|')] : line)
        .ToArray();
}
