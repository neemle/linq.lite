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
        var leastUsed = int.MaxValue;
        #endif
        const int ThrowsBeforeTheFirstRent = 5;
        for (var round = 0; round < 3; round++)
        {
            foreach (var fail in new[] { int.MaxValue, 700, ThrowsBeforeTheFirstRent })
            {
                results.Add(Chain(items, fail));
        #if PROBE
                var used = Inspect(seeded, items, "fail " + fail + ", round " + round, leaked);
                if (fail != ThrowsBeforeTheFirstRent) leastUsed = Math.Min(leastUsed, used);
        #endif
            }
        }
        Console.WriteLine(string.Join(",", results));
        #if PROBE
        Report(seeded, items, leaked, leastUsed);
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
            const int PerSize = 4;
            var seeded = new List<int[]>();
            for (var size = 16; size / 8 <= count; size <<= 1)
            {
                for (var copy = 0; copy < PerSize; copy++)
                {
                    var buffer = new int[size];
                    Array.Fill(buffer, -1);
                    ArrayPool<int>.Shared.Return(buffer);
                    seeded.Add(buffer);
                }
            }
            return seeded.ToArray();
        }

        static int Inspect(int[][] seeded, int[] items, string chain, List<string> leaked)
        {
            var used = 0;
            foreach (var buffer in seeded)
            {
                var found = 0;
                foreach (var value in buffer)
                {
                    if (Array.BinarySearch(items, value) >= 0) found++;
                }
                if (found > 0) leaked.Add(chain + ": " + found + " in a buffer of " + buffer.Length);
                if (Array.Exists(buffer, value => value != -1)) used++;
                Array.Fill(buffer, -1);
            }
            return used;
        }

        static void Report(int[][] seeded, int[] items, List<string> leaked, int leastUsed)
        {
            Console.WriteLine(leaked.Count == 0 ? "0" : string.Join("; ", leaked));
            Console.WriteLine(leastUsed);
            _ = Enumerable.ToList(Enumerable.Where(items, x => x > 0));
            var control = new List<string>();
            Inspect(seeded, items, "System.Linq", control);
            Console.WriteLine(control.Count);
        }
        #endif
        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    public void TheFirstCallOfABufferedToListAllocatesNoMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, rows) = Source(shortest: 1, "none", "few", "half", "all");

        var runs = Run(source, properties, rows);

        var least = runs.GroupBy(run => run.Name).Select(Least).ToArray();
        Assert.Equal(rows, least.Length);
        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, least.Select(Show)));
        var over = least.Where(line => line[1] > line[2] + FirstCallSlack(line.Name))
            .Concat(least.Where(line => line[3] > line[4]))
            .Select(Show);
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    // The first call of a process that rents pays for the pool's own objects, whichever side makes it. A row's primer
    // is the next row, so rows that all rent (a length of 1 never does) are primed by one that rents, and they are held
    // to the owner's allowance.
    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    public void AFirstBufferedToListInAProcessThatHasRentedStaysWithinTheFirstCallAllowance(params string[] properties)
    {
        const long Allowance = 48;
        var (source, rows) = Source(shortest: 100, "half", "all");

        var least = Run(source, properties, rows).GroupBy(run => run.Name).Select(Least).ToArray();

        Assert.Equal(rows, least.Length);
        var over = least.Where(line => line[1] > line[2] + Allowance || line[3] > line[4]).Select(Show);
        Assert.True(!over.Any(), string.Join(Environment.NewLine, over));
    }

    [Fact]
    public void BufferedToListCallsThatAnswerOrThrowReturnTheirBuffersAndClearNoValueWithoutReferences()
    {
        var generated = AllocationConsumer.Run("#define PROBE\n" + Marker, "-p:Configuration=Release");
        var classic = Harness.Classic(Marker);

        TestContext.Current.TestOutputHelper?.WriteLine(generated.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        var lines = Lines(generated.Output);
        Assert.True(lines.Length == 4, "not the four probe lines:" + Environment.NewLine + generated.Output);
        Assert.Equal(Assert.Single(Lines(classic.Output)), lines[0]);
        Assert.NotEqual("0", lines[1]);
        Assert.True(
            int.TryParse(lines[2], CultureInfo.InvariantCulture, out var leastUsed) && leastUsed > 0,
            "a chain that rents used no seeded buffer:" + Environment.NewLine + generated.Output);
    }

    private static string[] Lines(string text) =>
        text.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    private static long FirstCallSlack(string name) =>
        name.EndsWith("none", StringComparison.Ordinal) || name.EndsWith("few", StringComparison.Ordinal) ? 0 : 1024;

    // A row is measured in fresh processes of its own (SegmentedRowProcesses); the first-call columns take the least
    // of them on each side, and a steady-state column is compared the same way. A regression shows in every process.
    private static Counts[] Run(string source, string[] properties, int rows)
    {
        var result = AllocationConsumer.Run(source, properties);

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

    private static (string Source, int Rows) Source(int shortest, params string[] kinds)
    {
        var names = new List<string>();
        var rows = new List<string>();
        var shapes =
            from reference in new[] { false, true }
            from list in new[] { false, true }
            from generic in new[] { false, true }
            from length in new[] { 1, 100, 100_000, 2_000_000 }
            where length >= shortest && (length < 2_000_000 || (!reference && !list))
            from kept in kinds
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
            rows.Add(Row(index++, reference, (list, generic, length), kept));
        }

        return (SegmentedRowProcesses.Program(names, rows, pooled: true), index);
    }

    private static string Row(int index, bool reference, (bool List, bool Generic, int Length) shape, string kept)
    {
        var (g, l) = ("G" + index, "L" + index);
        var kind = reference ? "sealed class " : "struct ";
        return kind + g + " { public int V; }\n" + kind + l + " { public int V; }\n\n"
            + "static class Row" + index + "\n{\n"
            + Maker(g) + Maker(l)
            + "    static T[] Fill<T>(T[] items, Func<int, T> make)\n    {\n"
            + "        for (var i = 0; i < items.Length; i++) items[i] = make(i);\n"
            + "        return items;\n    }\n\n"
            + Header("Gen", g, shape) + " items.Where(p).ToList();\n"
            + Header("Lin", l, shape) + "\n        Enumerable.ToList(Enumerable.Where(items, p));\n\n"
            + Measured(g, l, shape, Limit(kept, shape.Length))
            + "}\n";
    }

    private static int Limit(string kept, int length) => kept switch
    {
        "none" => 0,
        "few" => Math.Min(3, length),
        "half" => length / 2,
        _ => length,
    };

    private static string Maker(string type) => "    static " + type + "[] Make" + type + "(int length) =>\n"
        + "        Fill(new " + type + "[length], i => new " + type + " { V = i });\n";

    private static string Header(string method, string type, (bool List, bool Generic, int Length) shape)
    {
        var item = shape.Generic ? "T" : type;
        var root = shape.List ? "List<" + item + ">" : item + "[]";
        var open = shape.Generic ? "<T>" : string.Empty;
        return "    static List<" + item + "> " + method + open + "(" + root + " items, Func<" + item
            + ", bool> p) =>";
    }

    private static string Made(string type, (bool List, bool Generic, int Length) shape) => shape.List
        ? "new List<" + type + ">(Make" + type + "(" + shape.Length + "))"
        : "Make" + type + "(" + shape.Length + ")";

    private static string Measured(string g, string l, (bool List, bool Generic, int Length) shape, int limit)
    {
        var gen = shape.Generic ? "Gen<" + g + ">" : "Gen";
        var lin = shape.Generic ? "Lin<" + l + ">" : "Lin";
        return "    public static void Run(string name, bool print)\n    {\n"
            + "        var generated = " + Made(g, shape) + ";\n"
            + "        var linq = " + Made(l, shape) + ";\n"
            + "        Func<" + g + ", bool> pg = x => x.V < " + limit + ";\n"
            + "        Func<" + l + ", bool> pl = x => x.V < " + limit + ";\n"
            + "        _ = " + gen + "(" + Empty(g, shape.List) + ", pg);\n"
            + "        _ = " + lin + "(" + Empty(l, shape.List) + ", pl);\n"
            + "        var first = Cost.Of(() => _ = " + gen + "(generated, pg));\n"
            + "        var firstLinq = Cost.Of(() => _ = " + lin + "(linq, pl));\n"
            + "        var again = Cost.Of(() => _ = " + gen + "(generated, pg));\n"
            + "        var againLinq = Cost.Of(() => _ = " + lin + "(linq, pl));\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq));\n"
            + "    }\n";
    }

    private static string Empty(string type, bool list) => list ? "new List<" + type + ">()" : "new " + type + "[0]";
}
