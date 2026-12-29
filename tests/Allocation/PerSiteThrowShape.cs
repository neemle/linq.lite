namespace LinqLite.Integration.Tests;

// One generic site behind a Select whose terminal itself throws: nothing found, a second element or a null lambda.
internal sealed record PerSiteThrowShape(string Root, string Layout, string Element, string Terminal, bool Keeps)
{
    private const string Parameters = " a, Func<T, bool> p, Func<T, int> s, Func<int, bool> q, Func<int, bool> r,"
        + " Func<int, int, int> f, Func<int, bool> none, Func<int, int, int> nothing)";

    private static readonly string[] Layouts = ["S", "WS", "SW", "WSW"];

    private static readonly string[] Missing =
        ["First()", "Last()", "Single()", "Min()", "Max()", "Aggregate(f)"];

    private static readonly string[] Always =
        ["First(r)", "Last(r)", "Single(r)", "ElementAt(9)"];

    private static readonly string[] Second = ["Single()", "Single(r)", "SingleOrDefault()", "SingleOrDefault(r)"];

    private static readonly string[] Null =
    [
        "Count(none)", "Any(none)", "All(none)", "First(none)", "FirstOrDefault(none)", "Last(none)",
        "LastOrDefault(none)", "Single(none)", "SingleOrDefault(none)", "Aggregate(nothing)", "Aggregate(0, nothing)",
    ];

    private static readonly (string Root, string Element)[] Sources =
        [("T[]", "int"), ("T[]", "string"), ("List<T>", "int")];

    public ThrowRow Row => new(
        string.Join(' ', Terminal, Keeps ? "all kept" : "none kept", Root, Layout, Element),
        Layout.Length + 1,
        Methods() + Make());

    public static IEnumerable<PerSiteThrowShape> All() =>
        from source in Sources
        from layout in Layouts
        from outcome in Outcomes(layout)
        select new PerSiteThrowShape(source.Root, layout, source.Element, outcome.Terminal, outcome.Keeps);

    private static IEnumerable<(string Terminal, bool Keeps)> Outcomes(string layout) =>
    [
        .. (layout.Contains('W') ? Missing : []).Concat(Always).Select(terminal => (terminal, false)),
        .. Second.Concat(Null).Select(terminal => (terminal, true)),
    ];

    private string Methods()
    {
        var fluent = "a";
        var classic = "a";
        var mapped = false;
        foreach (var link in Layout)
        {
            var (method, lambda) = link == 'S' ? ("Select", "s") : ("Where", mapped ? "q" : "p");
            fluent += "." + method + "(" + lambda + ")";
            classic = "Enumerable." + method + "(" + classic + ", " + lambda + ")";
            mapped |= link == 'S';
        }

        var open = Terminal.IndexOf('(', StringComparison.Ordinal);
        var arguments = Terminal[(open + 1)..^1];
        var given = arguments.Length == 0 ? string.Empty : ", " + arguments;
        return "    static void Fused<T>(" + Root + Parameters + " =>\n        _ = " + fluent + "." + Terminal + ";\n\n"
            + "    static void Linq<T>(" + Root + Parameters + " =>\n        _ = Enumerable." + Terminal[..open] + "("
            + classic + given + ");\n\n";
    }

    private string Make()
    {
        var kept = Keeps ? "true" : "false";
        var items = Element == "int" ? "1, 2, 3" : "\"a\", \"b\", \"c\"";
        var root = Root.Replace("T", Element, StringComparison.Ordinal);
        const string Passed = "(a, p, s, q, r, f, null!, null!)";
        return "    public static Probe Make()\n    {\n"
            + "        " + root + " a = new " + root + " { " + items + " };\n"
            + "        Func<" + Element + ", bool> p = x => " + kept + ";\n"
            + "        Func<" + Element + ", int> s = x => 1;\n"
            + "        Func<int, bool> q = x => " + kept + ";\n"
            + "        Func<int, bool> r = x => " + kept + ";\n"
            + "        Func<int, int, int> f = (total, x) => total + x;\n"
            + "        return new Probe(() => Fused<" + Element + ">" + Passed + ", () => Linq<" + Element + ">"
            + Passed + ");\n    }\n";
    }
}
