using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListWalkAllocationTests
{
    private static readonly (string Name, string Chain, int Links)[] Cells =
    [
        ("select-count", "a.Select(x => x).Count()", 2),
        ("select-select-count", "a.Select(x => x).Select(x => x).Count()", 3),
        ("select-first", "a.Select(x => x).First()", 2),
        ("select-select-first", "a.Select(x => x).Select(x => x).First()", 3),
        ("select-firstordefault", "a.Select(x => x).FirstOrDefault()", 2),
        ("select-select-firstordefault", "a.Select(x => x).Select(x => x).FirstOrDefault()", 3),
        ("select-where-count", "a.Select(x => x).Where(x => x!.GetHashCode() > 1).Count()", 3),
        ("select-where-select-count", "a.Select(x => x).Where(x => x!.GetHashCode() > 1).Select(x => x).Count()", 4),
        ("select-where-tolist", "a.Select(x => x).Where(x => x!.GetHashCode() > 1).ToList()", 3),
        ("select-where-select-tolist", "a.Select(x => x).Where(x => x!.GetHashCode() > 1).Select(x => x).ToList()", 4),
    ];

    private const string Measuring = """
        static class M
        {
            public static List<int> Data = new() { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18 };

            public static object? Sink;

            public static void Measure(string name, Action call)
            {
                for (var n = 0; n < 501; n++) call();
                var result = 0L;
                if (Sink is List<int> list)
                {
                    var start = GC.GetAllocatedBytesForCurrentThread();
                    Sink = new List<int>(list.Count);
                    result = GC.GetAllocatedBytesForCurrentThread() - start;
                }

                long worst = long.MinValue;
                long total = 0;
                for (var n = 0; n < 2997; n++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    call();
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before - result;
                    total += bytes;
                    if (bytes > worst) worst = bytes;
                }

                Console.WriteLine(name + " " + worst + " " + total);
                Sink = null;
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EveryCellWhoseWalkChangedAllocatesNothingBeyondItsResultList(bool generic)
    {
        var classic = Harness.Classic(Program(generic));
        var result = Harness.Run(Program(generic));

        Assert.All(Cells, cell => Assert.DoesNotContain(cell.Name + " 0 0", classic.Output, StringComparison.Ordinal));
        Assert.Empty(result.Diagnostics);
        Assert.Null(result.Failure);
        Assert.Equal(Cells.Sum(cell => cell.Links), Parity.InterceptorCount(result));
        Assert.Equal(
            Cells.Select(cell => cell.Name + " 0 0"),
            result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    private static string Program(bool generic)
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        for (var index = 0; index < Cells.Length; index++)
        {
            var run = "S" + index + ".Run" + (generic ? "<int>" : string.Empty) + "(M.Data)";
            var lists = Cells[index].Chain.EndsWith(".ToList()", StringComparison.Ordinal);
            var call = lists ? "M.Sink = " + run : "_ = " + run;
            text.Append("M.Measure(\"" + Cells[index].Name + "\", static () => " + call + ");\n");
        }

        text.Append('\n').Append(Measuring).Append('\n');
        for (var index = 0; index < Cells.Length; index++)
        {
            text.Append(Declaration(index, Cells[index].Chain, generic));
        }

        return text.ToString();
    }

    private static string Declaration(int index, string chain, bool generic)
    {
        var element = generic ? "E" : "int";
        var returned = chain.EndsWith(".ToList()", StringComparison.Ordinal) ? "List<" + element + ">"
            : chain.EndsWith(".Count()", StringComparison.Ordinal) ? "int"
            : generic && chain.EndsWith(".FirstOrDefault()", StringComparison.Ordinal) ? "E?"
            : element;
        return "static class S" + index + "\n{\n    public static " + returned + " Run" + (generic ? "<E>" : "")
            + "(List<" + element + "> a) =>\n        " + chain + ";\n}\n";
    }
}
