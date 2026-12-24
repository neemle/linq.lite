namespace LinqLite.Integration.Tests;

// One call site whose first selector throws on its second call while System.Linq fills an array or a list of known size.
internal sealed record SelectFillShape(string Terminal, bool List, string Layout, string Element)
{
    // S Select, K Skip(1), T Take(3), D Skip(0).
    private static readonly string[] Layouts = ["S", "SS", "SK", "ST", "SKT", "KS", "TS", "SKS", "SD", "SSKT"];

    // System.Linq inlines the fill of a window. Unoptimised generated code keeps that frame (LINQ-245, known limitation).
    private bool KeepsAFrame => Layout.IndexOfAny(['K', 'T']) >= 0;

    public static IEnumerable<SelectFillShape> All() =>
        from terminal in new[] { "ToArray", "ToList" }
        from list in new[] { false, true }
        from layout in Layouts
        from element in new[] { "int", "string" }
        select new SelectFillShape(terminal, list, layout, element);

    public ThrowRow Row(bool unoptimised)
    {
        var name = string.Join(' ', Terminal, List ? "list" : "array", Layout, Element);
        return new ThrowRow(name, Layout.Length + 1, Methods() + Make(unoptimised && KeepsAFrame ? 1 : 0));
    }

    private string Root => List ? "List<" + Element + ">" : Element + "[]";

    private string Selector => "Func<" + Element + ", " + Element + ">";

    private static string Method(char link) => link switch
    {
        'S' => "Select",
        'T' => "Take",
        _ => "Skip",
    };

    private static string Count(char link) => link switch
    {
        'K' => "1",
        'T' => "3",
        _ => "0",
    };

    private string Type(char link) => link == 'S' ? Selector : "int";

    private string Methods()
    {
        var parameters = string.Join(", ", Layout.Select((link, at) => Type(link) + " d" + at).Prepend(Root + " a"));
        var fluent = "a" + string.Concat(Layout.Select((link, at) => "." + Method(link) + "(d" + at + ")"));
        var classic = Layout.Select((link, at) => (Name: Method(link), Argument: "d" + at)).Aggregate(
            "a", (input, link) => "Enumerable." + link.Name + "(" + input + ", " + link.Argument + ")");
        return "    static void Fused(" + parameters + ") => _ = " + fluent + "." + Terminal + "();\n"
            + "    static void Linq(" + parameters + ") => _ = Enumerable." + Terminal + "(" + classic + ");\n";
    }

    private string Make(int further)
    {
        var items = Element == "int" ? "1, 2, 3, 4, 5" : "\"a\", \"b\", \"c\", \"d\", \"e\"";
        var arguments = string.Join(", ", Layout.Select((_, at) => "d" + at).Prepend("a"));
        return "    public static Probe Make()\n    {\n"
            + "        " + Root + " a = new " + Root + " { " + items + " };\n"
            + string.Concat(Layout.Select((link, at) =>
                "        " + Type(link) + " d" + at + " = " + (link == 'S' ? Lambda(at) : Count(link)) + ";\n"))
            + "        return new Probe(() => Fused(" + arguments + "), () => Linq(" + arguments + "), " + further
            + ");\n    }\n";
    }

    private string Lambda(int at) => at == Layout.IndexOf('S')
        ? "x => Calls.Hit(" + at + ") == 2 ? throw new InvalidOperationException(\"boom\") : x"
        : "x => { Calls.Hit(" + at + "); return x; }";
}
