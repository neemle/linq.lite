namespace LinqLite.Integration.Tests;

// The first call of an Append, Prepend or Concat chain, each row in a process of its own, with each side once first:
// the generated call that ran first is compared with the System.Linq call that ran first. An element type belongs to
// one side of one row, so neither side finds what the other has set up; Sum takes int, and no two Sum rows are
// neighbours, so the primer row of a Sum row sets up nothing of its instantiation.
internal static class WrapperFirstCallPrograms
{
    public const string GeneratedFirst = "generated-first";

    public const string LinqFirst = "linq-first";

    private const string Sink = """
        static class Sink
        {
            public static object? Value;
            public static long Number;
        }


        """;

    private static readonly string[] Roots = ["array", "list", "subclass"];

    private static readonly string[] Units =
    [
        "Append", "Prepend", "Append+Prepend", "Append+Append+Prepend+Append+Prepend",
        "Concat", "Concat+Concat+Concat", "Append+Concat+Prepend", "Concat+Append+Concat+Prepend",
        "Where+Append", "Select+Prepend", "Where+Select+Append+Prepend",
        "Where+Concat", "Select+Concat+Concat", "Where+Append+Concat",
        "Append+Where", "Concat+Select", "Append+Concat+Where+Select",
    ];

    private static readonly (string Terminal, string Item)[] Terminals =
    [
        ("Count", "struct"), ("Count", "class"), ("Sum", "int"), ("ToList", "struct"), ("ToList", "class"),
    ];

    public static (List<string> Names, string Source) Source()
    {
        var names = new List<string>();
        var rows = new List<string> { Sink };
        var shapes =
            from order in new[] { GeneratedFirst, LinqFirst }
            from root in Roots
            from unit in Units
            from terminal in Terminals
            select (order, root, unit, terminal);
        foreach (var (order, root, unit, (terminal, item)) in shapes)
        {
            rows.Add(Row(names.Count, root, unit, terminal, item, order == GeneratedFirst));
            names.Add(string.Join(' ', root, unit, terminal, item, order));
        }

        return (names, SegmentedRowProcesses.Program(names, rows, block: names.Count / 2));
    }

    private static string Row(int index, string root, string unit, string terminal, string item, bool generatedFirst)
    {
        var (g, l) = item == "int" ? ("int", "int") : ("G" + index, "L" + index);
        var declared = item switch
        {
            "int" => string.Empty,
            "struct" => "struct " + g + " { }\nstruct " + l + " { }\n",
            _ => "sealed class " + g + " { }\nsealed class " + l + " { }\n",
        };
        var own = root == "subclass"
            ? "sealed class Own" + index + "<T> : List<T>\n{\n    public Own" + index
                + "(IEnumerable<T> items) : base(items) { }\n}\n"
            : string.Empty;
        var sink = terminal == "ToList" ? "Sink.Value = " : "Sink.Number = ";
        var generated = "        var first = Cost.Of(() => " + sink + "Fused(g, gi, gm));\n";
        var linq = "        var firstLinq = Cost.Of(() => " + sink + "Linq(l, li, lm));\n";
        return declared + own + "\nstatic class Row" + index + "\n{\n"
            + Head("Fused", root, terminal, g)
            + "        items" + string.Concat(unit.Split('+').Select(link => "." + link + "(" + Argument(link) + ")"))
            + "." + terminal + "();\n\n"
            + Head("Linq", root, terminal, l)
            + "        Enumerable." + terminal + "(" + Nested(unit) + ");\n\n"
            + "    public static void Run(string name, bool print)\n    {\n"
            + "        var g = " + Made(index, root, g) + ";\n"
            + "        var l = " + Made(index, root, l) + ";\n"
            + "        " + g + " gi = " + Item(g) + ";\n"
            + "        " + l + " li = " + Item(l) + ";\n"
            + "        " + g + "[] gm = { gi, gi };\n"
            + "        " + l + "[] lm = { li, li };\n"
            + (generatedFirst ? generated + linq : linq + generated)
            + "        var again = Cost.Of(() => " + sink + "Fused(g, gi, gm));\n"
            + "        var againLinq = Cost.Of(() => " + sink + "Linq(l, li, lm));\n"
            + "        if (print) Console.WriteLine(string.Join('|', name, first, firstLinq, again, againLinq));\n"
            + "    }\n}\n\n";
    }

    private static string Head(string name, string root, string terminal, string element) =>
        "    static " + Result(terminal, element) + " " + name + "(" + Root(root, element) + " items, " + element
        + " item, " + element + "[] more) =>\n";

    private static string Nested(string unit) => unit.Split('+')
        .Aggregate("items", (source, link) => "Enumerable." + link + "(" + source + ", " + Argument(link) + ")");

    private static string Argument(string link) => link switch
    {
        "Concat" => "more",
        "Where" => "static x => true",
        "Select" => "static x => x",
        _ => "item",
    };

    private static string Result(string terminal, string item) => terminal == "ToList" ? "List<" + item + ">" : "int";

    private static string Root(string root, string item) => root == "array" ? item + "[]" : "List<" + item + ">";

    private static string Item(string type) => type == "int" ? "1" : "new " + type + "()";

    private static string Made(int index, string root, string item)
    {
        var array = "new " + item + "[] { " + Item(item) + ", " + Item(item) + ", " + Item(item) + " }";
        return root switch
        {
            "array" => array,
            "list" => "new List<" + item + ">(" + array + ")",
            _ => "(List<" + item + ">)new Own" + index + "<" + item + ">(" + array + ")",
        };
    }
}
