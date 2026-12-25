using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// A consumer built without optimisation keeps every box the compiler writes, so a null test of a value of an open
// type must not box. Both sides are one program in that build, the classic one with the generator off.
public sealed class UnoptimisedNullTestAllocationTests
{
    private static readonly (string Name, string Call)[] Cells =
    [
        ("max-enum", "o.Max(x => x.Status)"),
        ("max-date", "o.Max(x => x.Date)"),
        ("min-struct", "o.Min(x => new Money(x.Id))"),
        ("max-nullable", "o.Max(x => x.Shipped)"),
        ("maxby-enum", "o.MaxBy(x => x.Status)"),
        ("minby-date", "o.MinBy(x => x.Date)"),
        ("minby-struct", "o.MinBy(x => new Money(x.Id))"),
        ("maxby-nullable", "o.MaxBy(x => x.Shipped)"),
        ("maxby-open-int", "G.Top(o, x => x.Id)"),
        ("maxby-open-nullable", "G.Top(o, x => x.Shipped)"),
        ("maxby-open-text", "G.Top(o, x => x.Name)"),
        ("max-open-date", "G.Greatest(o, x => x.Date)"),
        ("join-int", "o.Join(o, a => a.Id, b => b.Id, (a, b) => 1).Count()"),
        ("join-date", "o.Join(o, a => a.Date, b => b.Date, (a, b) => 1).Count()"),
        ("join-tuple", "o.Join(o, a => (a.Id, a.Status), b => (b.Id, b.Status), (a, b) => 1).Count()"),
        ("join-nullable", "o.Join(o, a => a.Shipped, b => b.Shipped, (a, b) => 1).Count()"),
        ("join-text", "o.Join(o, a => a.Name, b => b.Name, (a, b) => 1).Count()"),
        ("leftjoin-int", "o.LeftJoin(o, a => a.Id, b => b.Id, (a, b) => 1).Count()"),
        ("rightjoin-int", "o.RightJoin(o, a => a.Id, b => b.Id, (a, b) => 1).Count()"),
        ("groupjoin-int", "o.GroupJoin(o, a => a.Id, b => b.Id, (a, b) => 1).Count()"),
        ("groupby-nullable", "o.GroupBy(x => x.Shipped).Count()"),
        ("min-date", "o.Min(x => x.Date)"),
        ("where-max-date", "dates.Where(x => x.Year > 0).Max()"),
        ("select-max-date", "o.Select(x => x.Date).Max()"),
        ("max-guid", "o.Max(x => x.Ref)"),
        ("max-timespan", "o.Max(x => x.Date.TimeOfDay)"),
        ("max-day-of-week", "o.Max(x => (DayOfWeek)(x.Id % 7))"),
        ("maxby-guid", "o.MaxBy(x => x.Ref)"),
        ("join-ints-sum", "ints.Join(list, x => x, y => y, (x, y) => x + y).Sum()"),
        ("join-other-key", "o.Join(o, x => x.Id, y => y.Id % 7, (x, y) => 1).Count()"),
        ("groupjoin-sum", "o.GroupJoin(o, x => x.Id % 7, y => y.Id % 7, (x, y) => x.Id).Sum()"),
        ("leftjoin-sum", "o.LeftJoin(o, x => x.Id, y => y.Id + 10, (x, y) => x.Id).Sum()"),
        ("repeat-open", "G.Repeated(7)"),
    ];

    private static readonly int[] Sizes = [0, 1, 200, 4097];

    private const string Types = """

        enum Status { New, Paid, Shipped, Cancelled }

        readonly struct Money(int value) : IComparable<Money>
        {
            public int Value => value;

            public int CompareTo(Money other) => value.CompareTo(other.Value);
        }

        sealed class Order(int id)
        {
            public int Id => id;

            public Status Status => (Status)(id % 4);

            public DateTime Date => new DateTime(2025, 1, 1).AddDays(id % 300);

            public DateTime? Shipped => id % 3 == 0 ? null : Date;

            public Guid Ref => new Guid(id, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

            public string? Name => id % 5 == 0 ? null : "n" + id % 50;
        }

        static class G
        {
            public static T? Top<T, TKey>(List<T> source, Func<T, TKey> key) => source.MaxBy(key);

            public static TKey? Greatest<T, TKey>(List<T> source, Func<T, TKey> key) => source.Max(key);

            public static T[] Repeated<T>(T value) => Enumerable.Repeat(value, 3).ToArray();
        }

        static class M
        {
            public static object? Sink;

            private static void Run(Func<object?> call)
            {
                try
                {
                    Sink = call();
                }
                catch (InvalidOperationException)
                {
                    Sink = "threw";
                }
            }

            public static void Measure(string name, Func<object?> call)
            {
                for (var n = 0; n < 3; n++) Run(call);
                var least = long.MaxValue;
                for (var n = 0; n < 5; n++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Run(call);
                    least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                }

                var value = Sink switch
                {
                    null => "null",
                    Order order => "order " + order.Id,
                    Money money => "money " + money.Value,
                    DateTime date => date.Ticks.ToString(),
                    int[] items => string.Join(",", items),
                    var other => other.ToString(),
                };
                Console.WriteLine(name + "|" + least + "|" + value);
            }
        }
        """;

    [Fact]
    public void ANullTestOfAnOpenTypeAllocatesNothingWithoutOptimisation()
    {
        var program = Program();

        var classic = ConsumerBuild.Run(program, "-p:Configuration=Debug", "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(program, "-p:Configuration=Debug", "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Contains("LQL0001", generated.ErrorLog, StringComparison.Ordinal);
        Assert.False(generated.ErrorLog.Contains("LQL0002", StringComparison.Ordinal), Refused(generated.ErrorLog));
        var allowed = Rows(classic.Output);
        var taken = Rows(generated.Output);
        Assert.Equal(Cells.Length * Sizes.Length, allowed.Count);
        Assert.Equal(allowed.Keys, taken.Keys);
        Assert.All(allowed.Keys, row => Assert.Equal(row + " " + allowed[row].Value, row + " " + taken[row].Value));
        var over = allowed.Keys.Where(row => taken[row].Bytes > allowed[row].Bytes)
            .Select(row => row + " generated " + taken[row].Bytes + " system.linq " + allowed[row].Bytes)
            .ToList();
        Assert.True(over.Count == 0, string.Join(Environment.NewLine, over));
    }

    private static string Refused(string log) => string.Join(Environment.NewLine, log
        .Split('\n')
        .SkipWhile(line => !line.Contains("LQL0002", StringComparison.Ordinal))
        .Take(20));

    private static Dictionary<string, (long Bytes, string Value)> Rows(string output) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split('|'))
        .ToDictionary(
            parts => parts[0], parts => (long.Parse(parts[1], CultureInfo.InvariantCulture), parts[2]));

    private static string Program()
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        text.Append("foreach (var size in new[] { " + string.Join(", ", Sizes) + " })\n{\n");
        text.Append("    var o = new List<Order>();\n    var dates = new List<DateTime>();\n");
        text.Append("    var ints = new int[size];\n    var list = new List<int>();\n");
        text.Append("    for (var i = 0; i < size; i++)\n    {\n        o.Add(new Order(i + 1));\n");
        text.Append("        dates.Add(o[i].Date);\n        ints[i] = i;\n        list.Add(i);\n    }\n\n");
        foreach (var cell in Cells)
        {
            text.Append("    M.Measure(\"").Append(cell.Name).Append(" \" + size, () => ").Append(cell.Call)
                .Append(");\n");
        }

        return text.Append("}\n").Append(Types).ToString();
    }
}
