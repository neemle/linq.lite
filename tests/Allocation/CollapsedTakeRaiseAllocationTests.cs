using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// A terminal that raises over the empty array a Take of no elements leaves behind Append or Prepend allocates its
// exception and no frame System.Linq does not leave, in a build of either kind (LINQ-674).
public sealed class CollapsedTakeRaiseAllocationTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        readonly record struct P(int A, string B);

        static class Cost
        {
            public static void Pair(string name, Func<object?> generated, Func<object?> linq)
            {
                var (bytes, text) = Of(generated);
                var (expected, message) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + text + "|" + message);
            }

            private static (long Bytes, string Text) Of(Func<object?> go)
            {
                var text = "answered";
                var least = long.MaxValue;
                Exception? kept = null;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    try { go(); }
                    catch (Exception raised) { kept = raised; }
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (kept != null) text = kept.GetType().Name;
                    if (round >= 20 && bytes < least) least = bytes;
                }

                return (least, text);
            }
        }

        @ROWS@
        """;

    private const string Row = """

        static class Row@N@
        {
            public static void Run(string name)
            {
                var none = new P[0];
                var some = new[] { new P(3, "x"), new P(4, "y") };
                var list = new List<P>(some);
                var item = new P(9, "z");
                var zero = some.Length - 2;
                Cost.Pair(name, () => @FLUENT@, () => @STATIC@);
            }
        }

        """;

    private static readonly string[] Roots = ["none", "some", "list"];

    private static readonly string[] Wrappers = ["Append", "Prepend"];

    private static readonly string[] Terminals = ["First", "Last", "Single", "Min", "ElementAt"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void ARaisingTerminalBehindATakeOfNoElementsCostsNoMoreThanSystemLinq(params string[] properties)
    {
        var (source, names) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        // The wrapper, the Take and the terminal of each row.
        Assert.Equal(names.Count * 3, Parity.InterceptorCount(result.GeneratedFiles));
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var rows = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(names, rows.Select(row => row[0]));
        Assert.All(rows, row => Assert.Equal(row[4], row[3]));
        Assert.All(rows, row => Assert.NotEqual("answered", row[3]));
        var over = rows
            .Where(row => Bytes(row[1]) > Bytes(row[2]))
            .Select(row => string.Join(' ', row.Take(3)));
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static (string Source, List<string> Names) Source()
    {
        var calls = new StringBuilder();
        var rows = new StringBuilder();
        var names = new List<string>();
        foreach (var root in Roots)
        {
            foreach (var wrapper in Wrappers)
            {
                foreach (var terminal in Terminals)
                {
                    var index = names.Count.ToString(CultureInfo.InvariantCulture);
                    var last = terminal == "ElementAt" ? ", zero" : string.Empty;
                    var given = terminal == "ElementAt" ? "zero" : string.Empty;
                    names.Add(root + " " + wrapper + " Take " + terminal);
                    calls.Append("Row" + index + ".Run(\"" + names[^1] + "\");\n");
                    rows.Append(Row.Replace("@N@", index, StringComparison.Ordinal)
                        .Replace(
                            "@FLUENT@",
                            root + "." + wrapper + "(item).Take(zero)." + terminal + "(" + given + ")",
                            StringComparison.Ordinal)
                        .Replace(
                            "@STATIC@",
                            "Enumerable." + terminal + "(Enumerable.Take(Enumerable." + wrapper + "(" + root
                                + ", item), zero)" + last + ")",
                            StringComparison.Ordinal));
                }
            }
        }

        return (Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@ROWS@", rows.ToString(), StringComparison.Ordinal), names);
    }
}
