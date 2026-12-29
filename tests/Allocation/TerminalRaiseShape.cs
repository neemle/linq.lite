namespace LinqLite.Integration.Tests;

// One chain whose terminal itself raises, with no lambda of the caller on the stack: an overflow or a missing element.
internal sealed record TerminalRaiseShape(string Terminal, bool List, string Layout, bool Generic)
{
    // W Where, S Select, K Skip(1), T Take(9), A Append.
    private static readonly string[] Layouts =
        ["W", "S", "WS", "SW", "WWWW", "K", "ST", "WK", "WTS", "SWK"];

    private static readonly string[] Terminals = ["Sum()", "ElementAt(20)", "ElementAt(-1)", "Last()", "First()"];

    public static IEnumerable<TerminalRaiseShape> All() =>
        from terminal in Terminals
        from list in new[] { false, true }
        from layout in terminal == "Sum()" ? Layouts.Append("A") : Layouts
        from generic in layout.Contains('A') ? new[] { false } : [false, true]
        select new TerminalRaiseShape(terminal, list, layout, generic);

    public ThrowRow Row() => new(
        string.Join(' ', Terminal, List ? "list" : "array", Layout, Generic ? "generic" : "closed"),
        Layout.Length + 1,
        Methods() + Make());

    private bool Missing => Terminal is "Last()" or "First()";

    private string Type => Generic ? "T" : "int";

    private string Root(string element) => List ? "List<" + element + ">" : element + "[]";

    private string Methods()
    {
        var parameters = Root(Type) + " a, Func<" + Type + ", bool> w, Func<" + Type + ", " + Type + "> s, Func<"
            + Type + ", int> i";
        var open = (Generic ? "<T>" : string.Empty) + "(" + parameters + ")";
        var links = Layout.Select((link, at) => Link(link, at)).ToArray();
        var fluent = "a" + string.Concat(links.Select(link => "." + link.Name + "(" + link.Argument + ")"));
        var classic = links.Aggregate(
            "a", (input, link) => "Enumerable." + link.Name + "(" + input + ", " + link.Argument + ")");
        var split = Terminal.IndexOf('(', StringComparison.Ordinal);
        var argument = Terminal[(split + 1)..^1];
        return "    static void Fused" + open + " => _ = " + fluent + "." + Terminal + ";\n"
            + "    static void Linq" + open + " => _ = Enumerable." + Terminal[..split] + "(" + classic
            + (argument.Length == 0 ? string.Empty : ", " + argument) + ");\n";
    }

    // A generic Sum needs an int element: its last Select maps to int.
    private (string Name, string Argument) Link(char link, int at) => link switch
    {
        'W' => ("Where", IsCounted(at) ? "x => true" : "w"),
        'S' => ("Select", Generic && Terminal == "Sum()" && at == Layout.LastIndexOf('S') ? "i" : "s"),
        'K' => ("Skip", "1"),
        'T' => ("Take", "9"),
        _ => ("Append", "int.MaxValue"),
    };

    private bool IsCounted(int at) =>
        Generic && Terminal == "Sum()" && Layout.Contains('S') && at > Layout.LastIndexOf('S');

    private string Make()
    {
        var call = (Generic ? "<int>" : string.Empty) + "(a, w, s, i)";
        return "    public static Probe Make()\n    {\n        " + Root("int") + " a = new " + Root("int")
            + " { 0, int.MaxValue, 1, int.MaxValue, 1 };\n"
            + "        Func<int, bool> w = x => " + (Missing ? "false" : "true") + ";\n"
            + "        Func<int, int> s = x => x;\n        Func<int, int> i = x => x;\n"
            + "        return new Probe(() => Fused" + call + ", () => Linq" + call + ");\n    }\n";
    }

    // Without a Select a generic chain has no Sum, and a chain that filters nothing out always has an element.
    public bool Raises => Terminal switch
    {
        "Sum()" => !Generic || Layout.Contains('S'),
        "Last()" or "First()" => Layout.Contains('W'),
        _ => true,
    };
}
