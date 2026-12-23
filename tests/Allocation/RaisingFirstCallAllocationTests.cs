using System.Globalization;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RaisingFirstCallAllocationTests
{
    private const string GeneratedFirst = "generated-first";

    private const string LinqFirst = "linq-first";

    private const string Fresh = "fresh";

    private const string Primed = "primed";

    private static readonly string[] Kinds = ["closed value", "closed reference", "generic value", "generic reference"];

    private static readonly string[] EveryElementLayouts = ["S", "SW"];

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
    }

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

    private static (string Source, List<string> Names) Source()
    {
        var names = new List<string>();
        var rows = new List<string>();
        var shapes =
            from row in Shapes()
            from start in new[] { Primed, Fresh }
            where start == Primed || row.Shape is { Outcome: RaisingShape.Empty, List: false }
            from order in new[] { GeneratedFirst, LinqFirst }
            select (row.Kind, row.Shape, start, order);

        foreach (var (kind, shape, start, order) in shapes.OrderByDescending(row => row.start)
            .ThenBy(row => row.order).ThenBy(row => row.Kind))
        {
            rows.Add(Row(names.Count, kind, shape, start == Fresh, order == GeneratedFirst));
            names.Add(shape.Name + " " + start + " " + order);
        }

        return (SegmentedRowProcesses.Program(names, rows), names);
    }

    private static string Row(int index, string kind, RaisingShape shape, bool fresh, bool generatedFirst)
    {
        var (g, l) = ("G" + index, "L" + index);
        var declared = kind.EndsWith("reference", StringComparison.Ordinal) ? "sealed class " : "struct ";
        var measured = Measured("first", shape, g, l, true, generatedFirst)
            + Measured("next", shape, g, l, false, generatedFirst)
            + Measured("again", shape, g, l, true, generatedFirst);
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
            + measured
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, next, nextLinq, again, "
            + "againLinq));\n    }\n}\n";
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
