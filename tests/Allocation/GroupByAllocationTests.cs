using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// Every GroupBy overload against System.Linq's own bytes: an array and a list, full, of one element and empty.
public sealed class GroupByAllocationTests
{
    private const string Key = "GroupBy(x => x % 3)";

    private const string Element = "GroupBy(x => x % 3, x => x + 1)";

    private const string Made = "GroupBy(x => x % 3, (k, g) => k)";

    private const string Both = "GroupBy(x => x % 3, x => x + 1, (k, g) => k)";

    private static readonly string[] Terminals =
    [
        "Count()", "Any()", "First()", "Last()", "ElementAt(1)", "ToArray()", "ToList()",
    ];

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
                try
                {
                    sink = call();
                }
                catch (Exception e) when (e is InvalidOperationException or ArgumentOutOfRangeException)
                {
                }
            }
        }
        """;

    [Theory]
    [InlineData(Key)]
    [InlineData(Element)]
    [InlineData(Made)]
    [InlineData(Both)]
    public void NoAnswerAllocatesMoreThanSystemLinq(string link)
    {
        var text = new StringBuilder("using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\n");
        text.Append("var full = Enumerable.Range(0, 100).ToArray();\nvar list = new List<int>(full);\n");
        text.Append("var one = new[] { 3 };\nvar none = new List<int>();\n");
        foreach (var source in new[] { "full", "list", "one", "none", "full.Where(x => x > 2)" })
        {
            foreach (var terminal in Terminals)
            {
                var name = source + "." + link + "." + terminal;
                text.Append("M.Measure(\"" + name.Replace("=", "~") + "\", () => " + name + ");\n");
            }
        }

        var (allowed, taken) = Measured(text.Append('\n').Append(Measuring).ToString());

        Assert.All(
            taken.Where(cell => cell.Key.StartsWith("full.", StringComparison.Ordinal)),
            cell => Assert.True(cell.Value < allowed[cell.Key], cell.Key + ": " + cell.Value));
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

    private static Dictionary<string, long> Bytes(string output) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .ToDictionary(line => line[..line.LastIndexOf('=')], line => long.Parse(line[(line.LastIndexOf('=') + 1)..]));
}
