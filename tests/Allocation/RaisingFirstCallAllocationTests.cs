using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RaisingFirstCallAllocationTests
{
    private const string GeneratedFirst = "generated-first";

    private const string LinqFirst = "linq-first";

    private const string Fresh = "fresh";

    private const string Primed = "primed";

    private const string Counted = "counted";

    private static readonly string[] Kinds = ["closed value", "closed reference", "generic value", "generic reference"];

    private static readonly string[] EveryElementLayouts = ["S", "SW"];

    // An index link, and a Select over one: each at a closed and a generic site, over an array and a list.
    private static readonly (string Kind, bool List, string Layout)[] IndexSites =
    [
        ("closed value", false, "X"),
        ("closed value", true, "XS"),
        ("generic reference", false, "XS"),
        ("generic reference", true, "X"),
    ];

    private const string Raised = """
        static class Raised
        {
            private static int s_count;

            public static int By(Action go)
            {
                s_count = 0;
                AppDomain.CurrentDomain.FirstChanceException += Add;
                go();
                AppDomain.CurrentDomain.FirstChanceException -= Add;
                return s_count;
            }

            private static void Add(
                object? sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs raised) => s_count++;
        }

        """;

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Release")]
    [InlineData(
        "-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false",
        "-p:UseSystemResourceKeys=true")]
    [InlineData("-p:Configuration=Release", "-p:UseSystemResourceKeys=true")]
    public void TheFirstRaiseOfAGeneratedFileAllocatesNoMoreThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, names) = Source();

        var rows = Measure(source, names.Count, properties);

        var over = new List<string>();
        foreach (var name in names.Where(name => name.EndsWith(GeneratedFirst, StringComparison.Ordinal)))
        {
            var shape = name[..^GeneratedFirst.Length];
            var generated = rows[name];
            var linq = rows[shape + LinqFirst];
            Compare(over, shape + "cold raise", generated[0], linq[1]);
            Compare(over, shape + "cold answer after it", generated[2], linq[3]);
            Compare(over, shape + "later raise, generated first", generated[4], generated[5]);
            Compare(over, shape + "later raise, System.Linq first", linq[4], linq[5]);
            if (shape.Contains(" " + RaisingShape.Empty + " array ", StringComparison.Ordinal))
            {
                Compare(over, shape + "first raise after System.Linq raised", linq[0], linq[5]);
            }
        }

        Assert.True(over.Count == 0, over.Count + " over:" + Environment.NewLine
            + string.Join(Environment.NewLine, over.Take(60)));
        var counted = rows.Where(row => row.Key.EndsWith(Counted, StringComparison.Ordinal)).ToArray();
        Assert.NotEmpty(counted);
        Assert.All(counted, row => Assert.Equal((row.Key, 1L, 1L), (row.Key, row.Value[0], row.Value[1])));
    }

    // The raising ends of a chain over a generated root: over int values, and over values of a type of its own.
    private static readonly string[][] IntEnds =
    [
        ["Single:"], ["Single:v => v > 0"], ["ElementAt:99"], ["ElementAt:-1"], ["First:v => v > 9"],
        ["Where:v => v > 9", "Min:"], ["Where:v => v > 9", "Max:"], ["Where:v => v > 9", "Aggregate:(a, b) => a"],
    ];

    private static readonly string[][] ReferenceEnds =
    [
        ["Single:"], ["SingleOrDefault:"], ["ElementAt:99"], ["First:v => v == null"], ["Last:v => v == null"],
        ["Where:v => v == null", "Aggregate:(a, b) => a"],
    ];

    private static readonly (string Root, string[] Links, bool Reference)[] GeneratedRoots =
    [
        ("Enumerable.Range(1, 3)", [], false),
        ("Enumerable.Repeat(1, 3)", [], false),
        ("Enumerable.Repeat(x, 3)", [], true),
        ("Enumerable.Range(1, 3)", ["Select:i => x"], true),
    ];

    [Theory]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false", "-p:TieredPGO=false")]
    [InlineData("-p:Configuration=Release")]
    public void TheFirstRaiseOverAGeneratedRootAllocatesFewerBytesThanTheSameSystemLinqCall(params string[] properties)
    {
        var (source, names, interceptors) = OverRoots();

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
        foreach (var name in names.Where(name => name.EndsWith(GeneratedFirst, StringComparison.Ordinal)))
        {
            var shape = name[..^GeneratedFirst.Length];
            var (generated, linq) = (rows[name], rows[shape + LinqFirst]);
            Assert.Equal((1L, 1L), (generated[2], linq[2]));
            if (generated[0] >= linq[0])
            {
                over.Add(shape + "first raise " + generated[0] + "/" + linq[0]);
            }

            if (generated[1] >= linq[1])
            {
                over.Add(shape + "next raise " + generated[1] + "/" + linq[1]);
            }
        }

        Assert.True(over.Count == 0, over.Count + " over:" + Environment.NewLine
            + string.Join(Environment.NewLine, over));
    }

    // Two rows of a shape, one of each side. Before it measures, each makes System.Linq raise the same end over an
    // array, so neither pays for the text of the message; the last column says the measured call raised.
    private static (string Source, List<string> Names, int Interceptors) OverRoots()
    {
        var names = new List<string>();
        var rows = new List<string>();
        var interceptors = 0;
        var shapes =
            from root in GeneratedRoots
            from end in root.Reference ? ReferenceEnds : IntEnds
            select (
                root.Root,
                Links: root.Links.Concat(end).Select(link => link.Split(':')).ToArray(),
                Prime: Linq(
                    root.Reference ? "new[] { x, x, x }" : "new[] { 1, 2, 3 }",
                    end.Select(link => link.Split(':'))));
        foreach (var (root, links, prime) in shapes)
        {
            var name = root + string.Concat(links.Select(link => "." + link[0] + "(" + link[1] + ")")) + " ";
            var fluent = root + string.Concat(links.Select(link => "." + link[0] + "(" + link[1] + ")"));
            interceptors += links.Length + 1;
            foreach (var (call, side) in new[] { (fluent, GeneratedFirst), (Linq(root, links), LinqFirst) })
            {
                rows.Add(RootRow(names.Count, prime, call));
                names.Add(name + side);
            }
        }

        return (SegmentedRowProcesses.Program(names, rows, block: 2), names, interceptors);
    }

    private static string Linq(string root, IEnumerable<string[]> links) => links.Aggregate(root, (source, link) =>
        "Enumerable." + link[0] + "(" + source + (link[1].Length == 0 ? "" : ", " + link[1]) + ")");

    private static string RootRow(int index, string prime, string call) =>
        "sealed class E" + index + " { }\n\nstatic class Row" + index + "\n{\n"
        + "    private static int s_raised;\n\n"
        + "    public static void Run(string name, bool print)\n    {\n"
        + "        var x = new E" + index + "();\n"
        + "        try { _ = " + prime + "; }\n"
        + "        catch (InvalidOperationException) { }\n        catch (ArgumentOutOfRangeException) { }\n"
        + "        Action go = () =>\n        {\n            try { _ = " + call + "; }\n"
        + "            catch (InvalidOperationException) { s_raised = 1; }\n"
        + "            catch (ArgumentOutOfRangeException) { s_raised = 1; }\n        };\n"
        + "        var first = Cost.Of(go);\n        var next = Cost.Of(go);\n"
        + "        if (print) Console.WriteLine(string.Join('|', name, first, next, s_raised));\n    }\n}\n";

    private static void Compare(List<string> over, string label, long generated, long linq)
    {
        if (generated > linq)
        {
            over.Add(label + " " + generated + "/" + linq);
        }
    }

    private static Dictionary<string, long[]> Measure(string source, int count, string[] properties)
    {
        var result = AllocationConsumer.Run(source, properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        Assert.NotEmpty(result.GeneratedFiles);
        TestContext.Current.TestOutputHelper?.WriteLine(result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('|'))
            .ToArray();
        Assert.DoesNotContain(lines, parts => parts[0] == "FAILED");
        Assert.Equal(count * SegmentedRowProcesses.FreshProcesses, lines.Length);
        var least = lines.GroupBy(parts => parts[0]).ToDictionary(row => row.Key, Least);
        Assert.Equal(count, least.Count);
        return least;
    }

    private static long[] Least(IEnumerable<string[]> runs) => runs
        .Select(parts => parts.Skip(1).Select(text => long.Parse(text, CultureInfo.InvariantCulture)).ToArray())
        .Aggregate((least, run) => [.. least.Zip(run, Math.Min)]);

    private static IEnumerable<(string Kind, RaisingShape Shape)> Shapes()
    {
        var all =
            from kind in Kinds
            from list in new[] { false, true }
            from layout in EveryElementLayouts
            from outcome in RaisingShape.Outcomes
            from terminal in RaisingShape.Terminals
            select (kind, shape: new RaisingShape(
                terminal.Terminal, terminal.Takes, outcome, list, layout, kind.StartsWith('g'), kind));
        return all.Where(row => row.shape.Raises
            && (row.shape is { Outcome: RaisingShape.Empty, List: false }
                || row.shape.Layout == "SW" && row.kind is "closed value" or "generic reference"));
    }

    private static IEnumerable<(string Kind, RaisingShape Shape)> IndexShapes() =>
        from site in IndexSites
        from outcome in RaisingShape.Outcomes
        from terminal in RaisingShape.Terminals
        let shape = new RaisingShape(
            terminal.Terminal, terminal.Takes, outcome, site.List, site.Layout, site.Kind.StartsWith('g'), site.Kind)
        where shape.Raises
        select (site.Kind, shape);

    private static (string Source, List<string> Names) Source()
    {
        var names = new List<string>();
        var rows = new List<string> { Raised };
        var shapes =
            from row in Shapes().Concat(IndexShapes())
            from start in new[] { Primed, Fresh }
            where start == Primed || row.Shape is { Outcome: RaisingShape.Empty, List: false }
            from order in new[] { GeneratedFirst, LinqFirst }
            select (row.Kind, row.Shape, start, order);

        foreach (var (kind, shape, start, order) in shapes.OrderByDescending(row => row.start)
            .ThenBy(row => row.order).ThenBy(row => row.Kind))
        {
            rows.Add(Row(names.Count, kind, shape, start == Fresh, Costs(names.Count, shape, order == GeneratedFirst)));
            names.Add(shape.Name + " " + start + " " + order);
        }

        foreach (var (kind, shape) in IndexShapes())
        {
            rows.Add(Row(names.Count, kind, shape, true, Counts(names.Count, shape)));
            names.Add(shape.Name + " " + Counted);
        }

        return (SegmentedRowProcesses.Program(names, rows), names);
    }

    private static string Costs(int index, RaisingShape shape, bool generatedFirst)
    {
        var (g, l) = ("G" + index, "L" + index);
        return Measured("first", shape, g, l, true, generatedFirst)
            + Measured("next", shape, g, l, false, generatedFirst)
            + Measured("again", shape, g, l, true, generatedFirst)
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, next, nextLinq, again, "
            + "againLinq));\n";
    }

    // System.Linq raises first in the process, then the generated call: the exceptions of each, not its bytes.
    private static string Counts(int index, RaisingShape shape) =>
        "        var linq = Raised.By(Caught(" + shape.Call("Linq", "L" + index, "l", true) + "));\n"
        + "        var generated = Raised.By(Caught(" + shape.Call("Fused", "G" + index, "g", true) + "));\n"
        + "        Console.WriteLine(string.Join('|', name, generated, linq));\n";

    private static string Row(int index, string kind, RaisingShape shape, bool fresh, string measured)
    {
        var (g, l) = ("G" + index, "L" + index);
        var declared = kind.EndsWith("reference", StringComparison.Ordinal) ? "sealed class " : "struct ";
        return declared + g + " { }\n" + declared + l + " { }\n\n"
            + "static class Row" + index + "\n{\n" + shape.Methods(g, l)
            + "    static Action Caught(Action go) => () =>\n    {\n        try { go(); }\n"
            + "        catch (InvalidOperationException) { }\n"
            + "        catch (ArgumentOutOfRangeException) { }\n    };\n\n"
            + "    public static void Run(string name, bool print)\n    {\n"
            + (fresh ? "        if (!print) return;\n" : string.Empty)
            + "        var keep = true;\n"
            + "        _ = Array.Empty<" + g + ">().Length + Array.Empty<" + l + ">().Length;\n"
            + shape.Inputs(g, "g", "new " + g + "()", Three(g))
            + shape.Inputs(l, "l", "new " + l + "()", Three(l))
            + shape.Lambdas(g, "g") + shape.Lambdas(l, "l")
            + measured + "    }\n}\n";
    }

    private static string Three(string type) => "new " + type + "(), new " + type + "(), new " + type + "()";

    private static string Measured(
        string name,
        RaisingShape shape,
        string g,
        string l,
        bool raises,
        bool generatedFirst)
    {
        var generated = "        var " + name + " = Cost.Of(Caught(" + shape.Call("Fused", g, "g", raises) + "));\n";
        var linq = "        var " + name + "Linq = Cost.Of(Caught(" + shape.Call("Linq", l, "l", raises) + "));\n";
        return generatedFirst ? generated + linq : linq + generated;
    }
}
