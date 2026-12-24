using System.Globalization;
using System.Text;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class AggregateFirstCallAllocationTests
{
    private const string GeneratedFirst = "generated-first";

    private const string LinqFirst = "linq-first";

    private static readonly string[] Layouts = ["W", "S", "WS", "SW", "SS", "SWSWS"];

    private static readonly string[] Outcomes = ["answered", "empty", "none kept"];

    // The open forms take an accumulator of a type parameter, so they stand only at generic sites.
    private static readonly string[] Forms = ["func", "seed", "selector", "open", "openselector"];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Debug", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:UseSystemResourceKeys=true")]
    public void TheFirstCallAndTheFirstRaiseAllocateNoMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var rows = Measure(properties);

        var over = rows.Where(row => row.Pairs.Any(pair => pair.Generated > pair.Linq)).Select(Show).ToList();

        Assert.NotEmpty(rows);
        Assert.True(over.Count == 0, over.Count + " over:" + Environment.NewLine
            + string.Join(Environment.NewLine, over.Take(60)));
    }

    private static Comparison[] Measure(string[] properties)
    {
        var (source, rows) = Source();

        var result = AllocationConsumer.Run(source, properties);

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
            (linqFirst.Values[2], linqFirst.Values[3]),
            (generatedFirst.Values[4], generatedFirst.Values[5]),
            (linqFirst.Values[4], linqFirst.Values[5]),
        ]);

    private static string Show(Comparison row) => row.Name + " (cold, later calls of both orders, new thread) "
        + string.Join(' ', row.Pairs.Select(pair => pair.Generated + "/" + pair.Linq));

    private static IEnumerable<AggregateRow> Shapes() =>
        from form in Forms
        from list in new[] { false, true }
        from generic in new[] { false, true }
        where generic || !form.StartsWith("open", StringComparison.Ordinal)
        from layout in Layouts
        from outcome in Outcomes
        where outcome != "none kept" || layout.Contains('W')
        from order in new[] { GeneratedFirst, LinqFirst }
        select new AggregateRow(form, list, generic, layout, outcome, order);

    private static (string Source, int Rows) Source()
    {
        var names = new List<string>();
        var rows = new List<string>();
        foreach (var shape in Shapes())
        {
            rows.Add(Row(names.Count, shape));
            names.Add(shape.Name);
        }

        return (SegmentedRowProcesses.Program(names, rows), names.Count);
    }

    private static string Row(int index, AggregateRow shape)
    {
        var (g, l) = ("G" + index, "L" + index);
        string[] names = shape.Form == "func" ? [g, l] : [g, l, "Sum" + g, "Sum" + l];
        var types = string.Concat(names.Select(name => "struct " + name + " { public int V; }\n"));
        return types + "\nstatic class Row" + index + "\n{\n" + shape.Maker(g) + shape.Maker(l) + shape.Methods(g, l)
            + Run(shape, g, l) + "}\n";
    }

    private static string Run(AggregateRow shape, string g, string l)
    {
        var generatedCall = Caught(shape.Call("Gen", g, "g", "generated"));
        var linqCall = Caught(shape.Call("Lin", l, "l", "linq"));
        var runs = shape.Order == GeneratedFirst
            ? new[] { ("first", generatedCall), ("firstLinq", linqCall) }
            : new[] { ("firstLinq", linqCall), ("first", generatedCall) };
        var measured = string.Concat(
            runs.Select(run => "        var " + run.Item1 + " = Cost.Of(" + run.Item2 + ");\n"));
        return "    static long OnThread(Action go)\n    {\n        long bytes = 0;\n"
            + "        var thread = new System.Threading.Thread(() => bytes = Cost.Of(go));\n"
            + "        thread.Start();\n        thread.Join();\n        return bytes;\n    }\n\n"
            + "    public static void Run(string name, bool print)\n    {\n"
            + "        var generated = " + shape.Made(g) + ";\n"
            + "        var linq = " + shape.Made(l) + ";\n"
            + shape.Lambdas(g, "g") + shape.Lambdas(l, "l")
            + measured
            + "        var again = Cost.Of(" + generatedCall + ");\n"
            + "        var againLinq = Cost.Of(" + linqCall + ");\n"
            + "        var other = OnThread(" + generatedCall + ");\n"
            + "        var otherLinq = OnThread(" + linqCall + ");\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq, other, "
            + "otherLinq));\n"
            + "    }\n";
    }

    private static string Caught(string call) =>
        "() => { try { _ = " + call + "; } catch (InvalidOperationException) { } }";

    private sealed record AggregateRow(
        string Form,
        bool List,
        bool Generic,
        string Layout,
        string Outcome,
        string Order)
    {
        private bool Open => Form.StartsWith("open", StringComparison.Ordinal);

        private bool Selects => Form.EndsWith("selector", StringComparison.Ordinal);

        public string Name => string.Join(
            ' ', Form, List ? "list" : "array", Generic ? "generic" : "closed", Layout, Outcome, Order);

        public string Maker(string type) =>
            "    static " + type + "[] Make" + type + "(int length)\n    {\n"
            + "        var items = new " + type + "[length];\n"
            + "        for (var i = 0; i < length; i++) items[i] = new " + type + " { V = i };\n"
            + "        return items;\n    }\n\n";

        public string Made(string type)
        {
            var items = "Make" + type + "(" + (Outcome == "empty" ? 0 : 3) + ")";
            return List ? "new List<" + type + ">(" + items + ")" : items;
        }

        public string Methods(string g, string l)
        {
            var open = !Generic ? string.Empty : Open ? "<T, TAcc>" : "<T>";
            var fluent = string.Concat(Layout.Select((link, at) =>
                (link == 'W' ? ".Where(" : ".Select(") + "d" + at + ")"));
            var classic = Enumerable.Range(0, Layout.Length).Aggregate(
                "items",
                (text, at) => "Enumerable." + (Layout[at] == 'W' ? "Where" : "Select") + "(" + text + ", d" + at + ")");
            return "    static " + Result(Element(g), g) + " Gen" + open + Parameters(g) + " =>\n        items" + fluent
                + ".Aggregate(" + Terminal(g) + ");\n\n"
                + "    static " + Result(Element(l), l) + " Lin" + open + Parameters(l)
                + " =>\n        Enumerable.Aggregate(" + classic + ", " + Terminal(l) + ");\n\n";
        }

        public string Call(string name, string type, string side, string items) =>
            name + (!Generic ? string.Empty : "<" + type + (Open ? ", Sum" + type : string.Empty) + ">") + "(" + items
            + string.Concat(Enumerable.Range(0, Layout.Length).Select(at => ", " + side + at)) + ", " + side + "f"
            + (Selects ? ", " + side + "r" : string.Empty) + (Open ? ", default(Sum" + type + ")" : string.Empty) + ")";

        public string Lambdas(string type, string side)
        {
            var seen = false;
            var text = new StringBuilder();
            var limit = Outcome == "none kept" ? "0" : "int.MaxValue";
            for (var at = 0; at < Layout.Length; at++)
            {
                var input = seen ? "int" : type;
                var read = seen ? "x" : "x.V";
                var body = Layout[at] == 'W' ? read + " < " + limit : read;
                var output = Layout[at] == 'W' ? "bool" : "int";
                text.Append("        Func<" + input + ", " + output + "> " + side + at + " = x => " + body + ";\n");
                seen |= Layout[at] == 'S';
            }

            var element = Element(type);
            var accumulator = Form == "func" ? element : "Sum" + type;
            var folded = Form == "func" ? "t" : "new Sum" + type + " { V = t.V + 1 }";
            text.Append("        Func<" + accumulator + ", " + element + ", " + accumulator + "> " + side
                + "f = (t, x) => " + folded + ";\n");
            return Selects
                ? text.Append("        Func<Sum" + type + ", int> " + side + "r = t => t.V;\n").ToString()
                : text.ToString();
        }

        private string Accumulator(string element, string type) =>
            Form == "func" ? element : Open ? "TAcc" : "Sum" + type;

        private string Element(string type) => Layout.Contains('S') ? "int" : type;

        private string Result(string element, string type) => Form switch
        {
            "func" => Generic && !Layout.Contains('S') ? "T" : element,
            "seed" => "Sum" + type,
            "open" => "TAcc",
            _ => "int",
        };

        private string Terminal(string type) => Form switch
        {
            "func" => "f",
            "seed" => "default(Sum" + type + "), f",
            "open" => "seed, f",
            "openselector" => "seed, f, r",
            _ => "default(Sum" + type + "), f, r",
        };

        private string Parameters(string type)
        {
            var root = Generic ? "T" : type;
            var seen = false;
            var text = new StringBuilder((List ? "List<" + root + ">" : root + "[]") + " items");
            for (var at = 0; at < Layout.Length; at++)
            {
                var input = seen ? "int" : root;
                text.Append(", Func<" + input + ", " + (Layout[at] == 'W' ? "bool" : "int") + "> d" + at);
                seen |= Layout[at] == 'S';
            }

            var element = seen ? "int" : root;
            var accumulator = Accumulator(element, type);
            text.Append(", Func<" + accumulator + ", " + element + ", " + accumulator + "> f");
            text.Append(Selects ? ", Func<" + accumulator + ", int> r" : string.Empty);
            text.Append(Open ? ", TAcc seed" : string.Empty);
            return "(" + text + ")";
        }
    }

    private sealed record Counts(string Name, long[] Values);

    private sealed record Comparison(string Name, (long Generated, long Linq)[] Pairs);
}
