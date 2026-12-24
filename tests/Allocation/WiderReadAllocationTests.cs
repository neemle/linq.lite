using System.Globalization;
using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

// The least bytes of a call, generator off and on, of the chains whose first link reads a sequence of string as one of
// object: over an array, a list and a stage, with every terminal.
public sealed class WiderReadAllocationTests
{
    private const string Support = """

        static class Data
        {
            public static readonly string[] Array = { "a", "bb", "ccc", "dd" };
            public static readonly object[] Wide = Array;
            public static readonly List<string> List = new(Array);
        }

        static class Cost
        {
            public static void Row(string name, Func<object?> go)
            {
                var outcome = "answered";
                for (var warm = 0; warm < 100; warm++) Run(go, ref outcome);
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Run(go, ref outcome);
                    least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                }

                Console.WriteLine(name + "|" + outcome + "|" + least);
            }

            private static void Run(Func<object?> go, ref string outcome)
            {
                try { go(); }
                catch (InvalidOperationException raised) { outcome = raised.GetType().Name; }
            }
        }
        """;

    private static readonly string[] Stages = ["", ".Where(x => x.Length > 1)", ".Select(x => x)"];

    private static readonly string[] Views = [".Where<object>(x => x != null)", ".Select<object, object>(x => x)"];

    private static readonly string[] Chains =
    [
        .. from root in new[] { "Data.Array", "Data.List" }
           from stage in Stages
           from view in Views
           select root + stage + view,
        "Data.Wide.Where(x => x != null)",
        "Data.Wide.Select(x => x)",
        "Data.Array.Skip<object>(1)",
        "Data.Array.Take<object>(3)",
    ];

    private static readonly TerminalKind[] Kinds =
        [.. TerminalForms.Tabled.Where(kind => !TerminalForms.OverInt(kind) && !TerminalForms.Builds(kind))];

    [Theory]
    [InlineData("-p:TieredCompilation=false")]
    [InlineData("-p:TieredCompilation=true")]
    public void AChainThatReadsAWiderElementNeverAllocatesMoreThanSystemLinq(string tiering)
    {
        string[] calls =
        [
            .. Chains.SelectMany(chain => Kinds.Select(
                kind => chain + "." + TerminalForms.Method(kind) + "(" + Arguments(kind) + ")")),
        ];
        var program = string.Concat(calls.Select((call, index) => "Cost.Row(\"" + index + "\", () => { _ = " + call
            + "; return null; });\n")) + Support;
        string[] properties = ["-p:Configuration=Release", "-p:ConcurrentGarbageCollection=false", tiering];

        var off = Rows(ConsumerBuild.Run(program, [.. properties, "-p:LinqLiteEnabled=false"]));
        var on = Rows(ConsumerBuild.Run(program, properties));

        Assert.Equal(calls.Length, off.Length);
        Assert.Equal(off.Select(row => row[..2]), on.Select(row => row[..2]));
        var over = calls.Where((_, index) => Bytes(on[index]) > Bytes(off[index])).ToList();
        Assert.True(over.Count == 0, over.Count + " rows: " + string.Join("\n", over.Take(20)));
        Assert.True(on.Sum(Bytes) < off.Sum(Bytes));
    }

    private static string[][] Rows(ConsumerResult result)
    {
        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        return
        [
            .. result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split('|')),
        ];
    }

    private static long Bytes(string[] row) => long.Parse(row[2], CultureInfo.InvariantCulture);

    private static string Arguments(TerminalKind kind) => TerminalForms.Argument(kind) switch
    {
        TerminalArgumentForm.Predicate => "x => \"ccc\".Equals(x)",
        TerminalArgumentForm.Index => "1",
        TerminalArgumentForm.Value => "Data.Wide[2]",
        TerminalArgumentForm.Fold => "(t, x) => x",
        TerminalArgumentForm.SeededFold => "0, (n, x) => n + 1",
        TerminalArgumentForm.SelectedFold => "0, (n, x) => n + 1, n => n * 2",
        _ => string.Empty,
    };
}
