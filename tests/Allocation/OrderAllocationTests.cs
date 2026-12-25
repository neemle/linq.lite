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
