// The first call of a Take(Range) chain in a process of its own, and the call after it, against System.Linq's.
using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RangeFirstCallAllocationTests
{
    private const string Generated = "generated";

    private const string Linq = "linq";

    // A link is the operator, a colon and its argument.
    private static readonly string[][] Counted =
    [
        ["Take:1..3"], ["Take:2.."], ["Take:^3.."], ["Take:..^2"], ["Select:e => e", "Take:1..4"],
        ["Select:e => e", "Take:^3..^1"], ["Take:1..^1", "Take:^3.."],
    ];

    // Over a Where the source has no count: from the start, then form C (start from the end) and form D (end alone).
    private static readonly string[][] Uncounted =
    [
        ["Where:e => e.V > 0", "Take:1..4"], ["Where:e => e.V > 0", "Take:^3.."],
        ["Where:e => e.V > 0", "Take:..^2"], ["Where:e => e.V > 0", "Take:^4..^1"],
        ["Where:e => e.V > 0", "Take:1..^1"], ["Where:e => e.V > 0", "Take:^3..", "Where:e => e.V > 1"],
    ];

    private static readonly string[] Ends = ["Count:", "First:", "Last:", "ToArray:", "ToList:"];

    // The ring kept between calls holds up to 1024 elements; over that bound a call still makes no more than its twin.
    private static readonly (int Length, string[] Links, string End)[] Bounds =
    [
        (2000, ["Where:e => e.V > 0", "Take:^1024.."], "Count:"),
        (2000, ["Where:e => e.V > 0", "Take:..^1024"], "Count:"),
        (2000, ["Where:e => e.V > 0", "Take:^1025.."], "Count:"),
        (2000, ["Where:e => e.V > 0", "Take:..^1025"], "Count:"),
        (100, ["Where:e => e.V > 0", "Take:^40.."], "Last:"),
    ];

    private static readonly (int Length, string[] Links, string End)[] Raises =
    [
        (8, ["Take:^0.."], "First:"), (8, ["Take:1..3"], "ElementAt:9"),
        (8, ["Where:e => e.V > 0", "Take:^3.."], "ElementAt:9"),
        (8, ["Where:e => e.V > 0", "Take:..^2"], "ElementAt:-1"),
        (8, ["Where:e => e.V < 5 ? true : throw new InvalidCastException()", "Take:^3.."], "Count:"),
        (8, ["Where:e => e.V < 5 ? true : throw new InvalidCastException()", "Take:..^2"], "Count:"),
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Release")]
    public void TheFirstAndTheNextCallOfARangeChainAllocateFewerBytesThanSystemLinq(params string[] properties)
    {
        var (source, names, interceptors) = Source();

        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.Equal(interceptors, result.GeneratedFiles.Sum(text => text.Split("[InterceptsLocation(").Length - 1));
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(names.Count * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var rows = lines.GroupBy(parts => parts[0]).ToDictionary(row => row.Key, Least);
        var over = new List<string>();
        foreach (var name in names.Where(name => name.EndsWith(Generated, StringComparison.Ordinal)))
        {
            var shape = name[..^Generated.Length];
            var (generated, linq) = (rows[name], rows[shape + Linq]);
            Assert.Equal(linq[2], generated[2]);
            if (generated[0] >= linq[0])
            {
                over.Add(shape + "first call " + generated[0] + "/" + linq[0]);
            }

            if (generated[1] >= linq[1] || (Kept(shape) && generated[1] != 0))
            {
                over.Add(shape + "next call " + generated[1] + "/" + linq[1]);
            }
        }

        Assert.True(over.Count == 0, over.Count + " over:" + Environment.NewLine
            + string.Join(Environment.NewLine, over));
    }

    // An answer that is no collection, with at most 1024 elements retained, costs nothing from the second call on.
    private static bool Kept(string shape) => !shape.Contains(".To", StringComparison.Ordinal)
        && !shape.Contains("1025", StringComparison.Ordinal) && !shape.Contains("ElementAt", StringComparison.Ordinal)
        && !shape.Contains("throw", StringComparison.Ordinal) && !shape.Contains("^0..", StringComparison.Ordinal);

    private static long[] Least(IEnumerable<string[]> runs) => runs
        .Select(parts => parts.Skip(1).Select(text => long.Parse(text, CultureInfo.InvariantCulture)).ToArray())
        .Aggregate((least, run) => [.. least.Zip(run, Math.Min)]);

    private static IEnumerable<(string Root, int Length, string[] Links, string End)> Shapes() =>
    [
        .. from root in new[] { "array", "list" }
           from links in Counted.Concat(Uncounted)
           from end in Ends
           select (root, 8, links, end),
        .. Bounds.Select(one => ("array", one.Length, one.Links, one.End)),
        .. Raises.Select(one => ("array", one.Length, one.Links, one.End)),
    ];

    // Two rows of a shape, one of each side, each the primer of the other, each over an element type of its own.
    private static (string Source, List<string> Names, int Interceptors) Source()
    {
        var names = new List<string>();
        var rows = new List<string>();
        var interceptors = 0;
        foreach (var (root, length, links, end) in Shapes())
        {
            var calls = links.Append(end).Select(link => link.Split(':', 2)).ToArray();
            var fluent = "a" + string.Concat(calls.Select(call => "." + call[0] + "(" + call[1] + ")"));
            var linq = calls.Aggregate("a", (source, call) =>
                "Enumerable." + call[0] + "(" + source + (call[1].Length == 0 ? "" : ", " + call[1]) + ")");
            var shape = root + " " + length + " " + fluent + " ";
            interceptors += calls.Length;
            rows.Add(Row(names.Count, root, length, fluent));
            names.Add(shape + Generated);
            rows.Add(Row(names.Count, root, length, linq));
            names.Add(shape + Linq);
        }

        return (SegmentedRowProcesses.Program(names, rows, block: 2), names, interceptors);
    }

    // The last column says whether the call raised.
    private static string Row(int index, string root, int length, string call)
    {
        var element = "E" + index;
        var made = root == "array" ? "made" : "new List<" + element + ">(made)";
        return "struct " + element + " { public int V; }\n\nstatic class Row" + index + "\n{\n"
            + "    private static int s_raised;\n\n"
            + "    public static void Run(string name, bool print)\n    {\n"
            + "        var made = new " + element + "[" + length + "];\n"
            + "        for (var i = 0; i < made.Length; i++) made[i].V = (i % 7) + 1;\n"
            + "        var a = " + made + ";\n"
            + "        Action go = () =>\n        {\n            try { _ = " + call + "; }\n"
            + "            catch (InvalidOperationException) { s_raised = 1; }\n"
            + "            catch (ArgumentOutOfRangeException) { s_raised = 1; }\n"
            + "            catch (InvalidCastException) { s_raised = 1; }\n        };\n"
            + "        var first = Cost.Of(go);\n        var next = Cost.Of(go);\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, next, s_raised));\n    }\n}\n";
    }
}
