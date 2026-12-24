using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Every answer over a collection root against System.Linq's own bytes: a full, a short, an empty and a derived source.
public sealed class CollectionRootAllocationTests
{
    private static readonly string[] Calls =
    [
        "Where(x => x > 2).Count()",
        "Where(x => x > 2).Select(x => x + 1).ToList()",
        "Select(x => x + 1).LastOrDefault()",
        "Select(x => x + 1).ToArray()",
        "Skip(1).Take(3).Sum()",
        "Where((x, i) => i > 0).FirstOrDefault()",
        "Any(x => x > 4)",
        "Count(x => x > 2)",
        "FirstOrDefault()",
        "Sum()",
        "Aggregate(1, (t, x) => t + x)",
        "Count()",
        "Any()",
        "ToList()",
        "ToArray<int>()",
        "Contains<int>(3)",
    ];

    public static TheoryData<string> Roots =>
        ["HashSet", "Queue", "Stack", "SortedSet", "LinkedList", "System.Collections.ObjectModel.Collection"];

    private const string Usings = "using System;\nusing System.Collections;\nusing System.Collections.Generic;\n"
        + "using System.Linq;\n\n";

    private const string Measuring = """
        static class M
        {
            private static object? sink;

            public static void Measure<T>(string name, Func<T> call)
            {
                for (var n = 0; n < 300; n++) Run(call);
                var least = long.MaxValue;
                for (var n = 0; n < 50; n++)
                {
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    Run(call);
                    least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                }

                Console.WriteLine(name + "=" + least);
            }

            private static void Run<T>(Func<T> call)
            {
                var value = call();
                if (value is Array or IList) sink = value;
            }
        }
        """;

    [Theory]
    [MemberData(nameof(Roots))]
    public void NoAnswerAllocatesMoreThanSystemLinq(string type)
    {
        var (allowed, taken) = Measured(Program(type));

        Assert.Contains(taken, cell => cell.Value < allowed[cell.Key]);
    }

    [Theory]
    [InlineData("Cast")]
    [InlineData("OfType")]
    public void AChainOverAMultiDimensionalArrayBoxesNothing(string opening)
    {
        var text = new StringBuilder(Usings);
        text.Append("var full = new[,] { { 1, 2, 3 }, { 4, 5, 6 } };\n");
        text.Append("var cube = new[,,] { { { 1, 2 }, { 3, 4 } } };\n");
        text.Append("var none = new int[0, 2];\n");
        foreach (var source in new[] { "full", "cube", "none" })
        {
            Append(text, source, opening + "<int>().");
        }

        var (allowed, taken) = Measured(text.Append('\n').Append(Measuring).ToString());

        Assert.Equal(0, taken["full.Where(x => x > 2).Count()"]);
        Assert.Equal(0, taken["cube.Sum()"]);
        Assert.True(allowed["full.Sum()"] > 0);
    }

    [Fact]
    public void ACastOverAGridAllocatesNoMoreThanSystemLinqForASizedResultOrAPosition()
    {
        var text = new StringBuilder(Usings);
        text.Append("var full = new int[64, 64];\nvar none = new int[0, 2];\n");
        string[] sized = ["Select(x => 1).ToArray()", "Select(x => 1).ToList()"];
        string[] placed =
        [
            "Take(100).Last()", "Select(x => 1).Take(100).Last()", "Skip(100).First()", "ElementAt(100)",
            "Skip(10).Take(100).ElementAtOrDefault(50)", "Take(100).LastOrDefault()",
        ];
        foreach (var call in sized.Concat(placed))
        {
            text.Append("M.Measure(\"full." + call + "\", () => full.Cast<object>()." + call + ");\n");
        }

        foreach (var call in sized)
        {
            text.Append("M.Measure(\"none." + call + "\", () => none.Cast<object>()." + call + ");\n");
        }

        var (allowed, taken) = Measured(text.Append('\n').Append(Measuring).ToString());

        Assert.True(taken["full.Take(100).Last()"] < allowed["full.Take(100).Last()"]);
    }

    private static (Dictionary<string, long> Allowed, Dictionary<string, long> Taken) Measured(string program)
    {
        var classic = Harness.Classic(program);
        var generated = Harness.Run(program);

        Assert.Empty(generated.Diagnostics);
        Assert.Null(generated.Failure);
        var allowed = Bytes(classic.Output);
        var taken = Bytes(generated.Output);
        Assert.Equal(allowed.Keys.Order(), taken.Keys.Order());
        Assert.All(taken, cell => Assert.True(
            cell.Value <= allowed[cell.Key], cell.Key + ": " + cell.Value + " over " + allowed[cell.Key]));
        return (allowed, taken);
    }

    private static string Program(string type)
    {
        var text = new StringBuilder(Usings);
        text.Append(type + "<int> full = new(Enumerable.Range(0, 20).ToArray()), one = new(new[] { 3 }), ");
        text.Append("none = new(), derived = new Derived();\n");
        foreach (var source in new[] { "full", "one", "none", "derived" })
        {
            Append(text, source, string.Empty);
        }

        return text.Append('\n').Append(Measuring).Append('\n')
            .Append("class Derived : " + type + "<int> { public Derived() : base(new[] { 1, 2, 3, 4, 5 }) { } }\n")
            .ToString();
    }

    private static void Append(StringBuilder text, string source, string opening)
    {
        foreach (var call in Calls)
        {
            text.Append("M.Measure(\"" + source + "." + call + "\", () => " + source + "." + opening + call + ");\n");
        }
    }

    private static Dictionary<string, long> Bytes(string output) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .ToDictionary(line => line[..line.LastIndexOf('=')], line => long.Parse(line[(line.LastIndexOf('=') + 1)..]));
}
