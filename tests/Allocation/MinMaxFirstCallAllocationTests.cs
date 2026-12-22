using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

// A row is measured in fresh processes, each side first once: whichever call runs first in a process pays the one-time
// costs the runtime shares between element types, so the cold column compares the generated call that ran first with
// the System.Linq call that ran first, and the later columns compare the calls that followed, in both orders. A call
// either answers or raises, and the first raise of a generated file is a row of its own. With tiering off the bound is
// strict: the generated call allocates at most what the System.Linq call does, the first call and the first raise
// included. With default tiering the same rows are printed and not compared against a figure.
public sealed class MinMaxFirstCallAllocationTests
{
    private const string GeneratedFirst = "generated-first";

    private const string LinqFirst = "linq-first";

    private static readonly string[] Layouts = ["S", "WS", "SW", "SS", "WW", "SWSWS"];

    private static readonly string[] Outcomes = ["answered", "empty", "none kept"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:ConcurrentGarbageCollection=false")]
    public void TheFirstCallAndTheFirstRaiseAllocateNoMoreThanTheSameSystemLinqCallWithTieringOff(
        params string[] properties)
    {
        var over = Measure(properties).Where(row => row.Pairs.Any(pair => pair.Generated > pair.Linq)).Select(Show);

        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, over));
        var overCount = over.Count();
        Assert.True(overCount == 0);
    }

    [Theory]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:UseSystemResourceKeys=true")]
    public void TheRowsOfDefaultTieringArePrintedAndNotComparedAgainstAFigure(params string[] properties)
    {
        var rows = Measure(properties);

        Assert.NotEmpty(rows);
    }

    private static Comparison[] Measure(string[] properties)
    {
        var (source, rows) = Source();

        var result = ConsumerBuild.Run(source, properties);

        TestContext.Current.TestOutputHelper?.WriteLine(result.BuildLog + result.Output);
        Assert.Equal(0, result.ExitCode);
        Assert.NotEmpty(result.GeneratedFiles);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.Equal(0, lines.Count(parts => parts[0] == "FAILED"));
        Assert.Equal(rows * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var least = lines.GroupBy(parts => parts[0]).Select(Least).ToDictionary(row => row.Name);
        Assert.Equal(rows, least.Count);
        var comparison = least.Values
            .Where(row => row.Name.EndsWith(GeneratedFirst, StringComparison.Ordinal))
            .Select(row => Compare(row, least[row.Name[..^GeneratedFirst.Length] + LinqFirst]))
            .ToArray();
        TestContext.Current.TestOutputHelper?.WriteLine(string.Join(Environment.NewLine, comparison.Select(Show)));
        return comparison;
    }

    private static Counts Least(IEnumerable<string[]> runs) => runs
        .Select(parts => new Counts(parts[0], [.. parts.Skip(1).Select(Bytes)]))
        .Aggregate((least, run) => new Counts(least.Name, [.. least.Values.Zip(run.Values, Math.Min)]));

    private static long Bytes(string text) => long.Parse(text, CultureInfo.InvariantCulture);

    private static Comparison Compare(Counts generatedFirst, Counts linqFirst) => new(
        generatedFirst.Name[..^GeneratedFirst.Length].Trim(),
        [
            (generatedFirst.Values[0], linqFirst.Values[1]),
            (generatedFirst.Values[2], generatedFirst.Values[3]),
            (generatedFirst.Values[4], generatedFirst.Values[5]),
            (linqFirst.Values[2], linqFirst.Values[3]),
            (linqFirst.Values[4], linqFirst.Values[5]),
        ]);

    private static string Show(Comparison row) => row.Name + " (cold, then the later calls of both orders) "
        + string.Join(' ', row.Pairs.Select(pair => pair.Generated + "/" + pair.Linq));

    private static (string Source, int Rows) Source()
    {
        var names = new List<string>();
        var rows = new List<string>();
        var shapes =
            from method in new[] { "Min", "Max" }
            from list in new[] { false, true }
            from generic in new[] { false, true }
            from layout in Layouts
            where !generic || layout.Contains('S')
            from outcome in Outcomes
            where outcome != "none kept" || layout.Contains('W')
            from order in new[] { GeneratedFirst, LinqFirst }
            select new Shape(method, list, generic, layout, outcome, order);
        var index = 0;
        foreach (var shape in shapes)
        {
            names.Add(shape.Name);
            rows.Add(Row(index++, shape));
        }

        return (SegmentedRowProcesses.Program(names, rows), index);
    }

    private static string Row(int index, Shape shape)
    {
        var (g, l) = ("G" + index, "L" + index);
        var kind = shape.Root == "int" ? string.Empty : "struct " + g + " { public int V; }\nstruct " + l
            + " { public int V; }\n\n";
        return kind + "static class Row" + index + "\n{\n"
            + shape.Maker(g) + shape.Maker(l) + Methods(shape, g, l) + Run(shape, g, l) + "}\n";
    }

    private static string Methods(Shape shape, string g, string l)
    {
        var open = shape.Generic ? "<T>" : string.Empty;
        return "    static int Gen" + open + shape.Parameters(g) + " => items" + shape.Fluent + "." + shape.Method
            + "();\n\n"
            + "    static int Lin" + open + shape.Parameters(l) + " =>\n        Enumerable." + shape.Method + "("
            + shape.Static + ");\n\n";
    }

    private static string Run(Shape shape, string g, string l)
    {
        var generatedCall = "() => { try { _ = " + shape.Call("Gen", g) + "(generated" + shape.Arguments("g") + "); }"
            + " catch (InvalidOperationException) { } }";
        var linqCall = "() => { try { _ = " + shape.Call("Lin", l) + "(linq" + shape.Arguments("l") + "); }"
            + " catch (InvalidOperationException) { } }";
        var runs = shape.Order == GeneratedFirst
            ? new[] { ("first", generatedCall), ("firstLinq", linqCall) }
            : new[] { ("firstLinq", linqCall), ("first", generatedCall) };
        var measured = string.Concat(
            runs.Select(run => "        var " + run.Item1 + " = Cost.Of(" + run.Item2 + ");\n"));
        return "    public static void Run(string name, bool print)\n    {\n"
            + "        var generated = " + shape.Made(g) + ";\n"
            + "        var linq = " + shape.Made(l) + ";\n"
            + shape.Lambdas(g, "g") + shape.Lambdas(l, "l")
            + measured
            + "        var again = Cost.Of(" + generatedCall + ");\n"
            + "        var againLinq = Cost.Of(" + linqCall + ");\n"
            + "        var third = Cost.Of(" + generatedCall + ");\n"
            + "        var thirdLinq = Cost.Of(" + linqCall + ");\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq, third, "
            + "thirdLinq));\n"
            + "    }\n";
    }

    private sealed record Shape(string Method, bool List, bool Generic, string Layout, string Outcome, string Order)
    {
        public string Root => Layout.Contains('S') ? "T" : "int";

        public string Name => string.Join(
            ' ', Method, List ? "list" : "array", Generic ? "generic" : "closed", Layout, Outcome, Order);

        public string Fluent => string.Concat(Layout.Select((link, at) =>
            (link == 'W' ? ".Where(" : ".Select(") + "d" + at + ")"));

        public string Static
        {
            get => Enumerable.Range(0, Layout.Length).Aggregate(
                "items",
                (text, at) => "Enumerable." + (Layout[at] == 'W' ? "Where" : "Select") + "(" + text + ", d" + at + ")");
        }

        public string Call(string name, string type) => name + (Generic ? "<" + type + ">" : string.Empty);

        public string Maker(string type) => Root == "int"
            ? string.Empty
            : "    static " + type + "[] Make" + type + "(int length)\n    {\n"
                + "        var items = new " + type + "[length];\n"
                + "        for (var i = 0; i < length; i++) items[i] = new " + type + " { V = i };\n"
                + "        return items;\n    }\n\n";

        public string Made(string type)
        {
            var length = Outcome == "empty" ? 0 : 3;
            var items = Root == "int" ? "new int[" + length + "]" : "Make" + type + "(" + length + ")";
            return List ? "new List<" + (Root == "int" ? "int" : type) + ">(" + items + ")" : items;
        }

        public string Parameters(string type)
        {
            var root = Generic ? "T" : Root == "int" ? "int" : type;
            var seen = false;
            var text = new StringBuilder((List ? "List<" + root + ">" : root + "[]") + " items");
            for (var at = 0; at < Layout.Length; at++)
            {
                var input = seen ? "int" : root;
                text.Append(", Func<" + input + ", " + (Layout[at] == 'W' ? "bool" : "int") + "> d" + at);
                seen |= Layout[at] == 'S';
            }

            return "(" + text + ")";
        }

        public string Arguments(string side) =>
            string.Concat(Enumerable.Range(0, Layout.Length).Select(at => ", " + side + at));

        public string Lambdas(string type, string side)
        {
            var seen = false;
            var text = new StringBuilder();
            var limit = Outcome == "none kept" ? "0" : "int.MaxValue";
            for (var at = 0; at < Layout.Length; at++)
            {
                var input = seen ? "int" : Root == "int" ? "int" : type;
                var read = input == "int" ? "x" : "x.V";
                var body = Layout[at] == 'W' ? read + " < " + limit : read;
                var output = Layout[at] == 'W' ? "bool" : "int";
                text.Append("        Func<" + input + ", " + output + "> " + side + at + " = x => " + body + ";\n");
                seen |= Layout[at] == 'S';
            }

            return text.ToString();
        }
    }

    private sealed record Counts(string Name, long[] Values);

    private sealed record Comparison(string Name, (long Generated, long Linq)[] Pairs);
}
