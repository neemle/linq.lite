using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OrderAllocationTests
{
    private static readonly (string Name, string Chain)[] Cells =
    [
        ("first", "M.Ints.Order().First()"),
        ("last", "M.Words.Order().Last()"),
        ("element-at", "M.Ints.OrderDescending().ElementAt(3)"),
        ("element-at-word", "M.Words.OrderDescending().ElementAt(3)"),
        ("count", "M.Ints.Order().Count()"),
        ("any", "M.List.Order().Any()"),
        ("contains", "M.List.Order().Contains(3)"),
        ("to-array", "M.Ints.Order().ToArray()"),
        ("to-array-word", "M.Words.Order().ToArray()"),
        ("to-list", "M.List.OrderDescending().ToList()"),
        ("where-to-array", "M.Ints.Where(x => x > 2).Order().ToArray()"),
        ("where-to-list", "M.List.Where(x => x > 2).Order().ToList()"),
        ("select-to-array", "M.Ints.Select(x => x + 1).Order().ToArray()"),
        ("select-behind-to-array", "M.Ints.Order().Select(x => x + 1).ToArray()"),
        ("where-behind-to-list", "M.Words.Order().Where(x => x.Length > 0).ToList()"),
        ("where-behind-first", "M.Ints.Order().Where(x => x > 2).First()"),
        ("by-first", "M.Ints.OrderBy(x => x % 5).First()"),
        ("by-last", "M.List.OrderByDescending(x => x % 5).Last()"),
        ("by-element-at", "M.Ints.OrderBy(x => x % 5).ElementAt(3)"),
        ("by-count", "M.Words.OrderBy(x => x.Length).Count()"),
        ("by-to-array", "M.Ints.OrderBy(x => x % 5).ToArray()"),
        ("by-to-list", "M.List.OrderByDescending(x => x % 5).ToList()"),
        ("by-word-to-list", "M.Words.OrderBy(x => x).ToList()"),
        ("by-where-to-array", "M.Ints.Where(x => x > 2).OrderBy(x => x % 5).ToArray()"),
        ("by-select-to-list", "M.Ints.OrderBy(x => x % 5).Select(x => x + 1).ToList()"),
        ("top-to-array", "M.Ints.OrderByDescending(x => x % 5).Take(10).ToArray()"),
        ("top-to-list", "M.Words.OrderBy(x => x).Take(3).ToList()"),
        ("skip-first", "M.Ints.OrderBy(x => x % 5).Skip(4).First()"),
        ("take-last", "M.List.Order().Take(5).Last()"),
        ("take-count", "M.Ints.OrderBy(x => x % 5).Take(5).Count()"),
        ("page-to-list", "M.Ints.Where(x => x > 2).OrderBy(x => x % 5).Skip(2).Take(5).ToList()"),
        ("page-select-to-array", "M.Ints.OrderBy(x => x % 5).Skip(2).Take(5).Select(x => x + 1).ToArray()"),
        ("compared-to-array", "M.Ints.Order(Comparer<int>.Default).ToArray()"),
        ("compared-by-first", "M.Words.OrderBy(x => x, StringComparer.Ordinal).First()"),
        ("compared-by-to-list", "M.Words.OrderByDescending(x => x, StringComparer.Ordinal).ToList()"),
        ("then-first", "M.Ints.OrderBy(x => x % 5).ThenBy(x => x % 3).First()"),
        ("then-last", "M.List.Order().ThenByDescending(x => x % 3).Last()"),
        ("then-element-at", "M.Words.OrderBy(x => x.Length).ThenBy(x => x).ElementAt(3)"),
        ("then-to-array", "M.Ints.OrderBy(x => x % 5).ThenByDescending(x => x % 3).ThenBy(x => x).ToArray()"),
        ("then-to-list", "M.Words.OrderByDescending(x => x).ThenBy(x => x.Length).ToList()"),
    ];

    private const string Measuring = """
        static class M
        {
            public static int[] Ints = { 9, 1, 8, 2, 7, 3, 6, 4, 5, 10, 18, 11, 17, 12, 16, 13, 15, 14 };

            public static List<int> List = new(Ints);

            public static string[] Words = { "i", "a", "h", "b", "g", "c", "f", "d", "e", "j" };

            public static object? Sink;

            public static void Measure(string name, Action call)
            {
                for (var n = 0; n < 501; n++) call();
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var n = 0; n < 1000; n++) call();
                Console.WriteLine(name + " " + (GC.GetAllocatedBytesForCurrentThread() - before) / 1000);
            }
        }
        """;

    [Fact]
    public void AnOrderedChainAllocatesNoMoreThanSystemLinq()
    {
        var classic = Harness.Classic(Program());
        var result = Harness.Run(Program());

        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        Assert.Equal(Cells.Sum(cell => Parity.Links(cell.Chain)), Parity.InterceptorCount(result));
        var allowed = Bytes(classic.Output);
        var taken = Bytes(result.Output);
        Assert.Equal(allowed.Keys, taken.Keys);
        Assert.All(taken, row => Assert.True(
            row.Value <= allowed[row.Key], row.Key + ": " + row.Value + " over " + allowed[row.Key]));
    }

    // A key of one or two bytes, at sizes under and over what the sorter keeps between calls, under either library.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ASortByAKeyOfOneOrTwoBytesAllocatesNoMoreThanSystemLinq(bool sizeOptimised)
    {
        var library = "-p:UseSizeOptimizedLinq=" + sizeOptimised;
        // A background collection charges some calls a few kilobytes more, on either side.
        const string Collection = "-p:ConcurrentGarbageCollection=false";

        var classic = ConsumerBuild.Run(Narrow, library, Collection, "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(Narrow, library, Collection, "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.Contains(generated.GeneratedFiles, text => text.Contains("class Ordering", StringComparison.Ordinal));
        var allowed = Bytes(classic.Output);
        var taken = Bytes(generated.Output);
        Assert.Equal(8 * 3 * 4, taken.Count);
        Assert.Equal(allowed.Keys, taken.Keys);
        Assert.All(taken, row => Assert.True(
            row.Value <= allowed[row.Key], row.Key + ": " + row.Value + " over " + allowed[row.Key]));
    }

    private const string Narrow = """
        foreach (var n in new[] { 3, 17, 1000, 20000 })
        {
            var rows = Enumerable.Range(0, n).Select(i => new Row(i)).ToArray();
            var list = new List<Row>(rows);
            M.Measure("bool-array/" + n, n, () => rows.OrderBy(r => r.Flag).ToArray());
            M.Measure("bool-list/" + n, n, () => list.OrderByDescending(r => r.Flag).ToList());
            M.Measure("bool-count/" + n, n, () => rows.OrderBy(r => r.Flag).Where(r => r.Id > -1).Count());
            M.Measure("byte-array/" + n, n, () => rows.OrderBy(r => r.Tiny).ToArray());
            M.Measure("byte-list/" + n, n, () => list.OrderByDescending(r => r.Tiny).ToList());
            M.Measure("byte-count/" + n, n, () => rows.OrderBy(r => r.Tiny).Where(r => r.Id > -1).Count());
            M.Measure("sbyte-array/" + n, n, () => rows.OrderBy(r => r.Signed).ToArray());
            M.Measure("sbyte-list/" + n, n, () => list.OrderByDescending(r => r.Signed).ToList());
            M.Measure("sbyte-count/" + n, n, () => rows.OrderBy(r => r.Signed).Where(r => r.Id > -1).Count());
            M.Measure("char-array/" + n, n, () => rows.OrderBy(r => r.Letter).ToArray());
            M.Measure("char-list/" + n, n, () => list.OrderByDescending(r => r.Letter).ToList());
            M.Measure("char-count/" + n, n, () => rows.OrderBy(r => r.Letter).Where(r => r.Id > -1).Count());
            M.Measure("short-array/" + n, n, () => rows.OrderBy(r => r.Small).ToArray());
            M.Measure("short-list/" + n, n, () => list.OrderByDescending(r => r.Small).ToList());
            M.Measure("short-count/" + n, n, () => rows.OrderBy(r => r.Small).Where(r => r.Id > -1).Count());
            M.Measure("ushort-array/" + n, n, () => rows.OrderBy(r => r.Unsigned).ToArray());
            M.Measure("ushort-list/" + n, n, () => list.OrderByDescending(r => r.Unsigned).ToList());
            M.Measure("ushort-count/" + n, n, () => rows.OrderBy(r => r.Unsigned).Where(r => r.Id > -1).Count());
            M.Measure("mode-array/" + n, n, () => rows.OrderBy(r => r.Mode).ToArray());
            M.Measure("mode-list/" + n, n, () => list.OrderByDescending(r => r.Mode).ToList());
            M.Measure("mode-count/" + n, n, () => rows.OrderBy(r => r.Mode).Where(r => r.Id > -1).Count());
            M.Measure("level-array/" + n, n, () => rows.OrderBy(r => r.Level).ToArray());
            M.Measure("level-list/" + n, n, () => list.OrderByDescending(r => r.Level).ToList());
            M.Measure("level-count/" + n, n, () => rows.OrderBy(r => r.Level).Where(r => r.Id > -1).Count());
        }

        enum Mode : byte { Off, Slow, Fast }

        enum Level : short { Low = -1, None = 0, High = 1 }

        sealed class Row(int id)
        {
            public int Id => id;
            public bool Flag => id % 3 == 0;
            public byte Tiny => (byte)id;
            public sbyte Signed => (sbyte)id;
            public char Letter => (char)id;
            public short Small => (short)id;
            public ushort Unsigned => (ushort)id;
            public Mode Mode => (Mode)(id % 3);
            public Level Level => (Level)(id % 3 - 1);
        }

        static class M
        {
            public static object? Sink;

            public static void Measure(string name, int size, Func<object> call)
            {
                var (warm, calls) = size > 1000 ? (40, 10) : (500, 200);
                for (var n = 0; n < warm; n++) Sink = call();
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (var n = 0; n < calls; n++) Sink = call();
                Console.WriteLine(name + " " + (GC.GetAllocatedBytesForCurrentThread() - before) / calls);
            }
        }
        """;

    private static Dictionary<string, long> Bytes(string output) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split(' '))
        .ToDictionary(parts => parts[0], parts => long.Parse(parts[1], CultureInfo.InvariantCulture));

    private static string Program()
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        foreach (var cell in Cells)
        {
            text.Append("M.Measure(\"").Append(cell.Name).Append("\", () => M.Sink = ").Append(cell.Chain)
                .Append(");\n");
        }

        return text.Append('\n').Append(Measuring).ToString();
    }
}
