using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class GenericSelectCountTimeTests
{
    private const double Tolerance = 1.10;

    private const double SlackNanoseconds = 3;

    private static readonly int[] Counts = [1, 2, 4, 8, 16, 32, 64];

    private static readonly (string Name, string Tail)[] Variants =
    [
        ("plain", string.Empty),
        ("where", ".Where(p)"),
    ];

    private static readonly (string Name, string Call, string Result)[] Terminals =
    [
        ("ElementAtOrDefault", ".ElementAtOrDefault(0)!", "R"),
        ("Count", ".Count()", "int"),
    ];

    private const string Support = """
        static class Time
        {
            public static void Row(string name, Action call)
            {
                for (var warm = 0; warm < 2000; warm++) call();
                var least = double.MaxValue;
                for (var round = 0; round < 25; round++)
                {
                    var start = System.Diagnostics.Stopwatch.GetTimestamp();
                    for (var index = 0; index < 1000; index++) call();
                    var elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalNanoseconds / 1000;
                    if (elapsed < least) least = elapsed;
                }

                Console.WriteLine(name + "|" + least.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            }
        }
        """;

    private static string Program()
    {
        var methods = new StringBuilder();
        var rows = new StringBuilder();
        foreach (var count in Counts)
        {
            foreach (var (variant, tail) in Variants)
            {
                foreach (var (terminal, call, result) in Terminals)
                {
                    var name = "S" + count + variant + terminal;
                    var chain = "a" + string.Concat(Enumerable.Repeat(".Select(f)", count)) + tail + call;
                    methods.Append("    public static " + result + " " + name
                        + "<R>(R[] a, Func<R, R> f, Func<R, bool> p) => " + chain + ";\n");
                    AppendRows(rows, name, count, variant, terminal);
                }
            }
        }

        return "using System;\nusing System.Linq;\n\nvar none = new int[0];\nvar one = new[] { 1 };\n"
            + "var noText = new string[0];\nvar oneText = new[] { \"a\" };\nFunc<int, int> f = x => x;\n"
            + "Func<int, bool> p = x => true;\nFunc<string, string> g = x => x;\nFunc<string, bool> q = x => true;\n"
            + rows + "\n" + Support + "\n\nstatic class G\n{\n" + methods + "}\n";
    }

    private static void AppendRows(StringBuilder rows, string name, int count, string variant, string terminal)
    {
        var label = count + " " + variant + " " + terminal;
        rows.Append("Time.Row(\"" + label + " int empty\", () => G." + name + "(none, f, p));\n");
        rows.Append("Time.Row(\"" + label + " int one\", () => G." + name + "(one, f, p));\n");
        rows.Append("Time.Row(\"" + label + " string empty\", () => G." + name + "(noText, g, q));\n");
        rows.Append("Time.Row(\"" + label + " string one\", () => G." + name + "(oneText, g, q));\n");
    }

    private static Dictionary<string, double> Parse(string output) => output
        .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split('|'))
        .ToDictionary(parts => parts[0], parts => double.Parse(parts[1], CultureInfo.InvariantCulture));

    [Fact]
    public void BuildingAChainOfOneToSixtyFourSelectsIsNoSlowerThanSystemLinqOverAnEmptyAndAOneElementSource()
    {
        var first = Over();
        var second = first.Count == 0 ? first : Over();

        var both = first.Intersect(second).ToList();
        Assert.True(both.Count == 0, string.Join(Environment.NewLine, both));
    }

    private static List<string> Over()
    {
        string[] properties = ["-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false"];

        var classic = ConsumerBuild.Run(Program(), [.. properties, "-p:LinqLiteEnabled=false"]);
        var generated = ConsumerBuild.Run(Program(), [.. properties, "-p:LinqLiteEnabled=true"]);

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.Empty(classic.GeneratedFiles);
        Assert.NotEmpty(generated.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(classic.Output + "--" + Environment.NewLine + generated.Output);
        var expected = Parse(classic.Output);
        var actual = Parse(generated.Output);
        Assert.Equal(expected.Count, actual.Count);
        return
        [
            .. expected
                .Where(row => actual[row.Key] > row.Value * Tolerance + SlackNanoseconds)
                .Select(row => row.Key + ": more than " + Tolerance + " times the time of System.Linq"),
        ];
    }
}
