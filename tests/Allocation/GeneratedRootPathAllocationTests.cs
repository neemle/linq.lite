// The paths of chains over a generated root that no other row measures: raises, wrappers, operands, foreign operands.
using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GeneratedRootPathAllocationTests
{
    // The fluent form is intercepted, the static form of the same chain is System.Linq's. An answer costs no byte.
    private static readonly (string Name, string Fused, string Linq)[] Answering =
    [
        ("range min", "Enumerable.Range(3, 4).Min()", "Enumerable.Min(Enumerable.Range(3, 4))"),
        ("range max", "Enumerable.Range(3, 4).Max()", "Enumerable.Max(Enumerable.Range(3, 4))"),
        ("repeat min", "Enumerable.Repeat(3, 4).Min()", "Enumerable.Min(Enumerable.Repeat(3, 4))"),
        ("repeat max", "Enumerable.Repeat(3, 4).Max()", "Enumerable.Max(Enumerable.Repeat(3, 4))"),
        ("range select append any", "Enumerable.Range(1, 3).Select(x => x + 1).Append(2).Any()",
            "Enumerable.Any(Enumerable.Append(Enumerable.Select(Enumerable.Range(1, 3), x => x + 1), 2))"),
        ("repeat select prepend any", "Enumerable.Repeat(4, 3).Select(x => x + 1).Prepend(2).Any()",
            "Enumerable.Any(Enumerable.Prepend(Enumerable.Select(Enumerable.Repeat(4, 3), x => x + 1), 2))"),
        ("range select concat any", "Enumerable.Range(1, 3).Select(x => x + 1).Concat(Data.Array).Any()",
            "Enumerable.Any(Enumerable.Concat(Enumerable.Select(Enumerable.Range(1, 3), x => x + 1), Data.Array))"),
        ("range append where sum", "Enumerable.Range(1, 3).Append(5).Where(x => x > 1).Sum()",
            "Enumerable.Sum(Enumerable.Where(Enumerable.Append(Enumerable.Range(1, 3), 5), x => x > 1))"),
        ("repeat concat select sum", "Enumerable.Repeat(4, 3).Concat(Data.Array).Select(x => x + 1).Sum()",
            "Enumerable.Sum(Enumerable.Select(Enumerable.Concat(Enumerable.Repeat(4, 3), Data.Array), x => x + 1))"),
        ("array concat range sum", "Data.Array.Concat(Enumerable.Range(1, 3)).Sum()",
            "Enumerable.Sum(Enumerable.Concat(Data.Array, Enumerable.Range(1, 3)))"),
        ("range concat repeat count", "Enumerable.Range(1, 3).Concat(Enumerable.Repeat(2, 2)).Count()",
            "Enumerable.Count(Enumerable.Concat(Enumerable.Range(1, 3), Enumerable.Repeat(2, 2)))"),
        ("where concat range contains", "Data.Array.Where(x => x > 2).Concat(Enumerable.Range(8, 3)).Contains(9)",
            "Enumerable.Contains(Enumerable.Concat(Enumerable.Where(Data.Array, x => x > 2), "
                + "Enumerable.Range(8, 3)), 9)"),
        ("array concat range to the last int", "Data.Array.Concat(Enumerable.Range(0, int.MaxValue - 5)).Count()",
            "Enumerable.Count(Enumerable.Concat(Data.Array, Enumerable.Range(0, int.MaxValue - 5)))"),
    ];

    // A raise or a new collection: what the call makes anyway, and nothing of the iterators System.Linq makes.
    private static readonly (string Name, string Fused, string Linq)[] Fewer =
    [
        ("range where min of none", "Enumerable.Range(3, 4).Where(x => x > 99).Min()",
            "Enumerable.Min(Enumerable.Where(Enumerable.Range(3, 4), x => x > 99))"),
        ("range where max of none", "Enumerable.Range(3, 4).Where(x => x > 99).Max()",
            "Enumerable.Max(Enumerable.Where(Enumerable.Range(3, 4), x => x > 99))"),
        ("range where fold of none", "Enumerable.Range(3, 4).Where(x => x > 99).Aggregate((a, b) => a + b)",
            "Enumerable.Aggregate(Enumerable.Where(Enumerable.Range(3, 4), x => x > 99), (a, b) => a + b)"),
        ("repeat where min of none", "Enumerable.Repeat(3, 4).Where(x => x > 99).Min()",
            "Enumerable.Min(Enumerable.Where(Enumerable.Repeat(3, 4), x => x > 99))"),
        ("repeat where select max of none", "Enumerable.Repeat(3, 4).Where(x => x > 99).Select(x => x).Max()",
            "Enumerable.Max(Enumerable.Select(Enumerable.Where(Enumerable.Repeat(3, 4), x => x > 99), x => x))"),
        ("repeat concat select tolist", "Enumerable.Repeat(4, 3).Concat(Data.Array).Select(x => x + 1).ToList()",
            "Enumerable.ToList(Enumerable.Select("
                + "Enumerable.Concat(Enumerable.Repeat(4, 3), Data.Array), x => x + 1))"),
        ("range concat null array", "Enumerable.Range(1, 3).Concat((int[])null!).Count()",
            "Enumerable.Count(Enumerable.Concat(Enumerable.Range(1, 3), (int[])null!))"),
        ("repeat select concat null list",
            "Enumerable.Repeat(1, 3).Select(x => x).Concat((List<int>)null!).Count()",
            "Enumerable.Count(Enumerable.Concat(Enumerable.Select(Enumerable.Repeat(1, 3), x => x), "
                + "(List<int>)null!))"),
        ("list concat repeat toarray", "Data.List.Concat(Enumerable.Repeat(7, 3)).ToArray()",
            "Enumerable.ToArray(Enumerable.Concat(Data.List, Enumerable.Repeat(7, 3)))"),
        ("where concat range of a negative count",
            "Data.Array.Where(x => x > 2).Concat(Enumerable.Range(1, Data.Negative)).Count()",
            "Enumerable.Count(Enumerable.Concat(Enumerable.Where(Data.Array, x => x > 2), "
                + "Enumerable.Range(1, Data.Negative)))"),
        ("range concat range past the last int",
            "Enumerable.Range(0, int.MaxValue).Concat(Enumerable.Range(0, 1)).Count()",
            "Enumerable.Count(Enumerable.Concat(Enumerable.Range(0, int.MaxValue), Enumerable.Range(0, 1)))"),
        ("range concat set tolist", "Enumerable.Range(3, 4).Concat(Data.Set).ToList()",
            "Enumerable.ToList(Enumerable.Concat(Enumerable.Range(3, 4), Data.Set))"),
        ("repeat concat queue tolist", "Enumerable.Repeat(7, 4).Concat(Data.Queue).ToList()",
            "Enumerable.ToList(Enumerable.Concat(Enumerable.Repeat(7, 4), Data.Queue))"),
        ("range concat stack tolist", "Enumerable.Range(3, 4).Concat(Data.Stack).ToList()",
            "Enumerable.ToList(Enumerable.Concat(Enumerable.Range(3, 4), Data.Stack))"),
    ];

    // Not above System.Linq, and as much as it: a root of no element is its empty array, so the rest of the chain is
    // its own; a negative operand raises before either side makes anything but the exception; a null first operand
    // gets the operand back as System.Linq's iterator before it raises (recorded on LINQ-398).
    private static readonly (string Name, string Fused, string Linq)[] NoMore =
    [
        ("array concat range of a negative count", "Data.Array.Concat(Enumerable.Range(1, Data.Negative)).Count()",
            "Enumerable.Count(Enumerable.Concat(Data.Array, Enumerable.Range(1, Data.Negative)))"),
        ("null concat range", "((int[])null!).Concat(Enumerable.Range(1, 2)).Count()",
            "Enumerable.Count(Enumerable.Concat((int[])null!, Enumerable.Range(1, 2)))"),
        ("empty range concat set tolist", "Enumerable.Range(3, 0).Concat(Data.Set).ToList()",
            "Enumerable.ToList(Enumerable.Concat(Enumerable.Range(3, 0), Data.Set))"),
        ("empty repeat concat queue tolist", "Enumerable.Repeat(7, 0).Concat(Data.Queue).ToList()",
            "Enumerable.ToList(Enumerable.Concat(Enumerable.Repeat(7, 0), Data.Queue))"),
    ];

    // One site that answers and raises: after a raise its next answer takes the carriers the raise gave back.
    private static readonly (string Name, string Site, string Answer, string Raise)[] Released =
    [
        ("single of a range", "Enumerable.Range(1, n).Single()", "1", "2"),
        ("single or default of a repeat", "Enumerable.Repeat(1, n).SingleOrDefault()", "1", "2"),
        ("first match of a range", "Enumerable.Range(1, 3).First(x => x > n)", "0", "9"),
        ("last match of a repeat", "Enumerable.Repeat(1, 3).Last(x => x > n)", "0", "9"),
        ("single match of a repeat", "Enumerable.Repeat(1, n).Single(x => x > 0)", "1", "2"),
        ("element of a range", "Enumerable.Range(1, 3).ElementAt(n)", "1", "9"),
        ("element before a range", "Enumerable.Range(1, 3).ElementAt(n)", "1", "-1"),
        ("element of a selected range", "Enumerable.Range(1, 3).Select(x => x).ElementAt(n)", "1", "9"),
        ("smallest of a filtered range", "Enumerable.Range(1, 3).Where(x => x > n).Min()", "0", "9"),
        ("fold of a filtered repeat", "Enumerable.Repeat(1, 3).Where(x => x > n).Aggregate((a, b) => b)", "0", "9"),
        ("negative range operand", "Data.Array.Concat(Enumerable.Range(1, n)).Sum()", "2", "-1"),
        ("negative repeat operand", "Data.Array.Concat(Enumerable.Repeat(1, n)).Sum()", "2", "-1"),
        ("range operand behind a null array",
            "(n > 0 ? Data.Array : null!).Concat(Enumerable.Range(1, 2)).Sum()", "1", "0"),
        ("repeat operand behind a null list",
            "(n > 0 ? Data.List : null!).Concat(Enumerable.Repeat(1, 2)).Sum()", "1", "0"),
    ];

    // The operand call raises after the root call took its carrier, which no later link gives back: the next call of
    // the site makes a new one, fewer bytes than System.Linq's iterators (LINQ-398, LINQ-387 criterion 5).
    private const string Lost = """

        Cost.After("root carrier before a negative operand", static () => { Held.Run(1); return null; },
            static () => { Held.Run(-1); return null; },
            static () =>
            {
                _ = Enumerable.Count(Enumerable.Concat(Enumerable.Range(1, 3), Enumerable.Range(1, 1)));
                return null;
            });

        static class Held
        {
            public static void Run(int count) =>
                _ = Enumerable.Range(1, 3).Concat(Enumerable.Range(1, count)).Count();
        }

        """;

    private const string Support = """

        static class Cost
        {
            public static void Row(string name, Func<object?> fused, Func<object?> linq)
            {
                var (bytes, outcome) = Of(fused);
                var (expected, reference) = Of(linq);
                Console.WriteLine(name + "|" + bytes + "|" + expected + "|" + outcome + "|" + reference);
            }

            // The least bytes of an answering call that follows a raising one at the same site.
            public static void After(string name, Func<object?> answer, Func<object?> raise, Func<object?>? linq = null)
            {
                var (answered, raised) = ("answered", "answered");
                for (var warm = 0; warm < 100; warm++)
                {
                    Run(answer, ref answered);
                    Run(raise, ref raised);
                }

                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    Run(raise, ref raised);
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Run(answer, ref answered);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (bytes < least) least = bytes;
                }

                var allowed = linq is null ? 0 : Of(linq).Bytes;
                Console.WriteLine(name + "|" + least + "|" + allowed + "|" + answered + "|" + raised);
            }

            // The measured delegates return a cached null, so only the call under them can allocate.
            private static (long Bytes, string Outcome) Of(Func<object?> go)
            {
                var outcome = "answered";
                for (var warm = 0; warm < 100; warm++) Run(go, ref outcome);
                var least = long.MaxValue;
                for (var round = 0; round < 40; round++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Run(go, ref outcome);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    if (bytes < least) least = bytes;
                }

                return (least, outcome);
            }

            private static void Run(Func<object?> go, ref string outcome)
            {
                try { go(); }
                catch (Exception raised) { outcome = raised.GetType().Name; }
            }
        }

        static class Data
        {
            public static readonly int[] Array = { 3, 1, 4, 1, 5 };
            public static readonly List<int> List = new(Array);
            public static readonly HashSet<int> Set = new(Array);
            public static readonly Queue<int> Queue = new(Array);
            public static readonly Stack<int> Stack = new(Array);
            public static int Negative = -1;
        }

        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=true")]
    public void APathOfAChainOverAGeneratedRootAllocatesFewerBytesThanSystemLinqAndNothingWhereItAnswers(
        string configuration,
        string tiering)
    {
        var rows = Measured(Program(), configuration, tiering);

        Assert.Equal(Answering.Length + Fewer.Length + NoMore.Length, rows.Count);
        Assert.All(rows.Values, row => Assert.Equal(row[4], row[3]));
        var over = rows.Values
            .Where(row => NoMore.Any(one => one.Name == row[0])
                ? Bytes(row[1]) > Bytes(row[2])
                : Bytes(row[1]) >= Bytes(row[2]))
            .Concat(Answering.Where(one => Bytes(rows[one.Name][1]) != 0).Select(one => rows[one.Name]))
            .Select(row => string.Join('|', row))
            .ToArray();
        Assert.True(over.Length == 0, over.Length + " rows:" + Environment.NewLine
            + string.Join(Environment.NewLine, over));
    }

    [Fact]
    public void ARaiseOverAGeneratedRootGivesItsCarriersBackForTheNextCallOfTheSite()
    {
        var rows = Measured(Releasing(), "-p:Configuration=Release", "-p:TieredCompilation=false");

        Assert.Equal(Released.Length + 1, rows.Count);
        Assert.All(rows.Values, row => Assert.Equal("answered", row[3]));
        Assert.All(rows.Values, row => Assert.NotEqual("answered", row[4]));
        var held = rows.Values
            .Where(row => Bytes(row[2]) == 0 ? Bytes(row[1]) != 0 : Bytes(row[1]) >= Bytes(row[2]))
            .Select(row => string.Join('|', row))
            .ToArray();
        Assert.True(held.Length == 0, held.Length + " rows:" + Environment.NewLine
            + string.Join(Environment.NewLine, held));
    }

    private static Dictionary<string, string[]> Measured(string program, params string[] properties)
    {
        var result = AllocationConsumer.Run(program, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        return result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToDictionary(parts => parts[0]);
    }

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static string Program()
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        foreach (var (name, fused, linq) in Answering.Concat(Fewer).Concat(NoMore))
        {
            text.Append("Cost.Row(\"" + name + "\", static () => { _ = " + fused + "; return null; },\n"
                + "    static () => { _ = " + linq + "; return null; });\n");
        }

        return text.Append(Support).ToString();
    }

    private static string Releasing()
    {
        var calls = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        var sites = new StringBuilder();
        for (var index = 0; index < Released.Length; index++)
        {
            var (name, site, answer, raise) = Released[index];
            var held = "S" + index;
            calls.Append("Cost.After(\"" + name + "\", static () => { " + held + ".Run(" + answer
                + "); return null; },\n    static () => { " + held + ".Run(" + raise + "); return null; });\n");
            sites.Append("static class " + held + "\n{\n    private static int s_limit;\n\n"
                + "    public static void Run(int limit)\n    {\n        s_limit = limit;\n        _ = "
                + Limited(site) + ";\n    }\n}\n\n");
        }

        return calls.Append(Lost).Append(Support).Append(sites).ToString();
    }

    // A lambda reads the limit from a field, so no call makes a closure.
    private static string Limited(string site) => site
        .Replace("x > n)", "x > s_limit)", StringComparison.Ordinal)
        .Replace("(n)", "(limit)", StringComparison.Ordinal)
        .Replace(", n)", ", limit)", StringComparison.Ordinal)
        .Replace("(n > 0", "(limit > 0", StringComparison.Ordinal);
}
