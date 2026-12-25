using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RunSortAllocationTests(ITestOutputHelper output)
{
    // What a rare first call may take over System.Linq.
    private const long FirstCallSlack = 48;

    private static readonly (string Name, string Type, string Key)[] Keys =
    [
        ("long", "long", "(long)(at % 97)"),
        ("ulong", "ulong", "(ulong)(at % 97)"),
        ("date", "DateTime", "new DateTime(2000, 1, 1).AddDays(at % 97)"),
        ("offset", "DateTimeOffset", "new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero).AddDays(at % 97)"),
        ("span", "TimeSpan", "TimeSpan.FromSeconds(at % 97)"),
        ("double", "double", "at % 97 - 40.5"),
        ("decimal", "decimal", "at % 97 - 40.5m"),
    ];

    private static readonly int[] Sizes = [2, 17, 100000];

    // The first two ordered chains of a program take some three hundred bytes over System.Linq whatever sorts them:
    // two that keep System.Linq's sort, over element types not measured here, run first and are not compared.
    private const string Warming = """
        _ = new[] { 2, 1 }.OrderBy(x => x).ThenBy(x => x).ToArray();
        _ = new[] { 2U, 1U }.OrderBy(x => x).ThenBy(x => x).ToArray();

        """;

    private const string Measuring = """
        static class M
        {
            public static object? Sink;

            public static void Measure(string name, int calls, Action call)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                call();
                var first = GC.GetAllocatedBytesForCurrentThread() - before;
                for (var n = 0; n < calls; n++) call();
                before = GC.GetAllocatedBytesForCurrentThread();
                for (var n = 0; n < calls; n++) call();
                Console.WriteLine(name + " " + first + " " + (GC.GetAllocatedBytesForCurrentThread() - before) / calls);
            }
        }
        """;

    [Fact]
    public void ASortByAWideQuietKeyAllocatesNoMoreThanSystemLinqAtEverySize()
    {
        var classic = Harness.Classic(Program());
        var result = Harness.Run(Program());

        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        var allowed = Bytes(classic.Output);
        var taken = Bytes(result.Output);
        Assert.Equal(allowed.Keys, taken.Keys);
        foreach (var (name, row) in taken)
        {
            output.WriteLine(name + " first " + row.First + "/" + allowed[name].First
                + " later " + row.Later + "/" + allowed[name].Later);
        }

        Assert.All(taken, row => Assert.True(
            row.Value.First <= allowed[row.Key].First + FirstCallSlack && row.Value.Later <= allowed[row.Key].Later,
            row.Key + ": " + row.Value + " over " + allowed[row.Key]));
    }

    private static Dictionary<string, (long First, long Later)> Bytes(string text) => text
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split(' '))
        .ToDictionary(
            parts => parts[0],
            parts => (long.Parse(parts[1], CultureInfo.InvariantCulture),
                long.Parse(parts[2], CultureInfo.InvariantCulture)));

    private static string Program()
    {
        var text = new StringBuilder("using System;\nusing System.Linq;\n\n" + Warming);
        var makers = new StringBuilder("static class K\n{\n");
        foreach (var (name, type, key) in Keys)
        {
            foreach (var size in Sizes)
            {
                var field = name + "_" + size;
                var calls = size > 1000 ? 3 : 200;
                makers.Append("    public static ").Append(type).Append("[] ").Append(field)
                    .Append(" = Enumerable.Range(0, ").Append(size).Append(").Select(at => ").Append(key)
                    .Append(").ToArray();\n");
                text.Append("_ = K.").Append(field).Append(";\n").Append("M.Measure(\"").Append(field)
                    .Append("\", ").Append(calls).Append(", () => M.Sink = K.").Append(field)
                    .Append(".OrderBy(x => x).ToArray());\n");
            }
        }

        return text.Append('\n').Append(makers).Append("}\n\n").Append(Measuring).ToString();
    }
}
