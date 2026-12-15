using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SegmentedToListTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        @CALLS@

        static class Cost
        {
            public static long Of(Action go)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                go();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
        }

        @ROWS@
        """;

    private const string Marker = """
        using System;
        using System.Buffers;
        using System.Collections.Generic;
        using System.Linq;

        var items = new int[1000];
        for (var i = 0; i < items.Length; i++) items[i] = 0x5A5A0000 + i + 1;
        var results = new List<int>();
        for (var round = 0; round < 3; round++)
        {
            results.Add(Chain(items, int.MaxValue));
            results.Add(Chain(items, 700));
            results.Add(Chain(items, 5));
        }
        Console.WriteLine(string.Join(",", results));
        Console.WriteLine(Readable());

        static int Chain(int[] items, int fail)
        {
            try
            {
                var seen = 0;
                return items.Where(x => ++seen == fail ? throw new InvalidOperationException("boom") : x > 0)
                    .ToList().Count;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Readable()
        {
            var found = 0;
            var held = new List<int[]>();
            for (var size = 16; size <= 1 << 20; size <<= 1)
            {
                for (var take = 0; take < 8; take++)
                {
                    var buffer = ArrayPool<int>.Shared.Rent(size);
                    held.Add(buffer);
                    found += buffer.Count(value => (value & unchecked((int)0xFFFF0000)) == 0x5A5A0000);
                }
            }
            return found;
        }
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    public void TheFirstCallOfABufferedToListAllocatesNoMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, rows) = Source();

        var runs = Enumerable.Range(0, FreshProcesses).Select(_ => Run(source, properties, rows)).ToArray();

        var least = Enumerable.Range(0, rows).Select(row => Least(runs.Select(run => run[row]))).ToArray();
        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, least.Select(Show)));
        var over = least.Where(line => line[1] > line[2] + FirstCallSlack(line.Name))
            .Concat(least.Where(line => line[3] > line[4]))
            .Select(Show);
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    [Fact]
    public void NoValueIsReadableInThePoolAfterBufferedToListCallsThatAnswerOrThrow()
    {
        var generated = Harness.Run(Marker);
        var classic = Harness.Classic(Marker);

        Assert.NotEmpty(generated.GeneratedSources);
        var answers = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(classic.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[0], answers[0]);
        Assert.Equal("0", answers[1]);
    }

    private static long FirstCallSlack(string name) =>
        name.EndsWith("none", StringComparison.Ordinal) || name.EndsWith("few", StringComparison.Ordinal) ? 0 : 1024;

    // The first call of a process meets the first use of types and of ArrayPool<T>.Shared, 4 to 8 KB that land on
    // whichever call is first, so the first-call rows take the least of fresh processes on each side; a steady-state
    // row is compared the same way and a regression shows in every process.
    private const int FreshProcesses = 3;

    private static Counts[] Run(string source, string[] properties, int rows)
    {
        var result = ConsumerBuild.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .Select(parts => new Counts(parts[0], [.. parts.Skip(1).Select(Bytes)]))
            .ToArray();
        Assert.Equal(rows, lines.Length);
        return lines;
    }

    private static Counts Least(IEnumerable<Counts> runs) => runs
        .Aggregate((least, run) => new Counts(least.Name, [.. least.Values.Zip(run.Values, Math.Min)]));

    private static string Show(Counts row) => row.Name + " " + string.Join(' ', row.Values);

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private sealed record Counts(string Name, long[] Values)
    {
        public long this[int column] => Values[column - 1];
    }

    private static (string Source, int Rows) Source()
    {
        var calls = new StringBuilder();
        var rows = new StringBuilder();
        var shapes =
            from reference in new[] { false, true }
            from list in new[] { false, true }
            from generic in new[] { false, true }
            from length in new[] { 1, 100, 100_000, 2_000_000 }
            where length < 2_000_000 || (!reference && !list)
            from kept in new[] { "none", "few", "half", "all" }
            select (reference, list, generic, length, kept);
        var index = 0;
        foreach (var (reference, list, generic, length, kept) in shapes)
        {
            var name = string.Join(
                ' ',
                reference ? "class" : "struct",
                list ? "list" : "array",
                generic ? "generic" : "closed",
                length,
                kept);
            calls.Append("Row" + index + ".Run(\"" + name + "\");\n");
            rows.Append(Row(index++, reference, list, generic, length, kept));
        }

        return (Program.Replace("@CALLS@", calls.ToString(), StringComparison.Ordinal)
            .Replace("@ROWS@", rows.ToString(), StringComparison.Ordinal), index);
    }

    private static string Row(int index, bool reference, bool list, bool generic, int length, string kept)
    {
        var limit = kept switch
        {
            "none" => 0,
            "few" => Math.Min(3, length),
            "half" => length / 2,
            _ => length,
        };
        var (g, l) = ("G" + index, "L" + index);
        var kind = reference ? "sealed class " : "struct ";
        var root = (string type) => list ? "List<" + type + ">" : type + "[]";
        var made = (string type) => list
            ? "new List<" + type + ">(Make" + type + "(" + length + "))"
            : "Make" + type + "(" + length + ")";
        var maker = (string type) => "    static " + type + "[] Make" + type + "(int length) =>\n"
            + "        Fill(new " + type + "[length], i => new " + type + " { V = i });\n";
        var open = generic ? "<T>" : string.Empty;
        var item = (string type) => generic ? "T" : type;
        var call = (string name, string type) => name + (generic ? "<" + type + ">" : string.Empty);
        var empty = (string type) => list ? "new List<" + type + ">()" : "new " + type + "[0]";
        return kind + g + " { public int V; }\n" + kind + l + " { public int V; }\n\n"
            + "static class Row" + index + "\n{\n"
            + maker(g) + maker(l)
            + "    static T[] Fill<T>(T[] items, Func<int, T> make)\n    {\n"
            + "        for (var i = 0; i < items.Length; i++) items[i] = make(i);\n"
            + "        return items;\n    }\n\n"
            + "    static List<" + item(g) + "> Gen" + open + "(" + root(item(g)) + " items, Func<" + item(g)
            + ", bool> p) => items.Where(p).ToList();\n"
            + "    static List<" + item(l) + "> Lin" + open + "(" + root(item(l)) + " items, Func<" + item(l)
            + ", bool> p) =>\n        Enumerable.ToList(Enumerable.Where(items, p));\n\n"
            + "    public static void Run(string name)\n    {\n"
            + "        var generated = " + made(g) + ";\n"
            + "        var linq = " + made(l) + ";\n"
            + "        Func<" + g + ", bool> pg = x => x.V < " + limit + ";\n"
            + "        Func<" + l + ", bool> pl = x => x.V < " + limit + ";\n"
            + "        _ = " + call("Gen", g) + "(" + empty(g) + ", pg);\n"
            + "        _ = " + call("Lin", l) + "(" + empty(l) + ", pl);\n"
            + "        var first = Cost.Of(() => _ = " + call("Gen", g) + "(generated, pg));\n"
            + "        var firstLinq = Cost.Of(() => _ = " + call("Lin", l) + "(linq, pl));\n"
            + "        var again = Cost.Of(() => _ = " + call("Gen", g) + "(generated, pg));\n"
            + "        var againLinq = Cost.Of(() => _ = " + call("Lin", l) + "(linq, pl));\n"
            + "        Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq));\n"
            + "    }\n}\n";
    }
}
