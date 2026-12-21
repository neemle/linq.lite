using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SegmentedToListTests
{
    private const string Marker = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        #if PROBE
        using System.Buffers;
        #endif

        var items = new int[1000];
        for (var i = 0; i < items.Length; i++) items[i] = 0x5A5A0000 + i + 1;
        var results = new List<int>();
        #if PROBE
        var seeded = Seed(items.Length);
        var leaked = new List<string>();
        #endif
        for (var round = 0; round < 3; round++)
        {
            foreach (var fail in new[] { int.MaxValue, 700, 5 })
            {
                results.Add(Chain(items, fail));
        #if PROBE
                Inspect(seeded, items, "fail " + fail + ", round " + round, leaked);
        #endif
            }
        }
        Console.WriteLine(string.Join(",", results));
        #if PROBE
        Report(seeded, items, leaked);
        #endif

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

        #if PROBE
        static int[][] Seed(int count)
        {
            var seeded = new List<int[]>();
            for (var size = 16; size / 8 <= count; size <<= 1)
            {
                var buffer = new int[size];
                Array.Fill(buffer, -1);
                ArrayPool<int>.Shared.Return(buffer);
                seeded.Add(buffer);
            }
            return seeded.ToArray();
        }

        static void Inspect(int[][] seeded, int[] items, string chain, List<string> leaked)
        {
            foreach (var buffer in seeded)
            {
                var found = 0;
                foreach (var value in buffer)
                {
                    if (Array.BinarySearch(items, value) >= 0) found++;
                }
                if (found > 0) leaked.Add(chain + ": " + found + " in a buffer of " + buffer.Length);
            }
        }

        static int Cleared(int[][] seeded)
        {
            var cleared = 0;
            foreach (var buffer in seeded)
            {
                if (Array.IndexOf(buffer, 0) >= 0) cleared++;
            }
            return cleared;
        }

        static void Report(int[][] seeded, int[] items, List<string> leaked)
        {
            Console.WriteLine(leaked.Count == 0 ? "0" : string.Join("; ", leaked));
            Console.WriteLine(Cleared(seeded));
            foreach (var buffer in seeded) Array.Fill(buffer, -1);
            _ = Enumerable.ToList(Enumerable.Where(items, x => x > 0));
            var control = new List<string>();
            Inspect(seeded, items, "System.Linq", control);
            Console.WriteLine(control.Count);
        }
        #endif
        """;

    [Theory]
    [InlineData(
        "-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    [InlineData(
        "-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    public void TheFirstCallOfABufferedToListAllocatesNoMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, rows) = Source();

        var runs = Run(source, properties, rows);

        var least = runs.GroupBy(run => run.Name).Select(Least).ToArray();
        Assert.Equal(rows, least.Length);
        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, least.Select(Show)));
        var over = least.Where(line => line[1] > line[2] + FirstCallSlack(line.Name))
            .Concat(least.Where(line => line[3] > line[4]))
            .Select(Show);
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    // The program seeds the shared int pool with arrays it keeps, runs every chain, and after each one reads only those
    // arrays (never renting), so what it finds was written by the program or by the generated code, never residue of
    // dead heap objects. Output lines: answers, leak report, seeded buffers a chain used, control (System.Linq; never
    // asserted).
    [Fact]
    public void NoValueIsReadableInThePoolAfterBufferedToListCallsThatAnswerOrThrow()
    {
        var generated = ConsumerBuild.Run("#define PROBE\n" + Marker, "-p:Configuration=Release");
        var classic = Harness.Classic(Marker);

        TestContext.Current.TestOutputHelper?.WriteLine(generated.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        var lines = Lines(generated.Output);
        Assert.Equal(Lines(classic.Output)[0], lines[0]);
        Assert.Equal("0", lines[1]);
        Assert.True(int.Parse(lines[2], CultureInfo.InvariantCulture) > 0, "the chains never used the seeded buffers");
    }

    private static string[] Lines(string text) =>
        text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    private static long FirstCallSlack(string name) =>
        name.EndsWith("none", StringComparison.Ordinal) || name.EndsWith("few", StringComparison.Ordinal) ? 0 : 1024;

    // A row is measured in fresh processes of its own (SegmentedRowProcesses); the first-call columns take the least
    // of them on each side, and a steady-state column is compared the same way. A regression shows in every process.
    private static Counts[] Run(string source, string[] properties, int rows)
    {
        var result = ConsumerBuild.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(rows * SegmentedRowProcesses.FreshProcesses, lines.Length);
        return [.. lines.Select(parts => new Counts(parts[0], [.. parts.Skip(1).Select(Bytes)]))];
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
        var names = new List<string>();
        var rows = new List<string>();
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
            names.Add(name);
            rows.Add(Row(index++, reference, list, generic, length, kept));
        }

        return (SegmentedRowProcesses.Program(names, rows), index);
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
            + "    public static void Run(string name, bool print)\n    {\n"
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
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq));\n"
            + "    }\n}\n";
    }
}
