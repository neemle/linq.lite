// A generic site behind a Select whose lambda or the terminal's throws; the rows still over are recorded on LINQ-355.
namespace LinqLite.Integration.Tests;

internal sealed record SelectLambdaThrowShape(string Terminal, bool List, string Layout, bool InTerminal)
{
    private const string Lambdas = ", Func<T, bool> p, Func<T, int> s, Func<int, bool> r, Func<int, int> m)";

    private static readonly string[] Testing =
        ["First(r)", "Last(r)", "Single(r)", "SingleOrDefault(r)", "FirstOrDefault(r)", "LastOrDefault(r)"];

    private static readonly string[] Mapping = ["Min(m)", "Max(m)", "ToDictionary(m)"];

    private static readonly string[] Plain =
        ["First()", "Last()", "Single()", "Min()", "Max()", "Contains(9)", "ToHashSet()", "ToDictionary(m)"];

    private static readonly string[] Longer = ["ST", "SA", "SP"];

    private static readonly string[] Behind = ["First()", "Last()", "Sum()", "Count(r)", "ToList()", "ToArray()"];

    public static IEnumerable<SelectLambdaThrowShape> All() =>
        from list in new[] { false, true }
        from layout in new[] { "S", "WS" }.Concat(Longer)
        from outcome in Longer.Contains(layout)
            ? Behind.Where(terminal => Takes(layout, terminal)).Select(terminal => (Terminal: terminal, In: false))
            : Testing.Concat(Mapping).Select(terminal => (Terminal: terminal, In: true))
                .Concat(Plain.Where(terminal => Takes(layout, terminal))
                    .Select(terminal => (Terminal: terminal, In: false)))
        select new SelectLambdaThrowShape(outcome.Terminal, list, layout, outcome.In);

    private static bool Takes(string layout, string terminal) => layout switch
    {
        "S" => terminal != "Contains(9)",
        "ST" => terminal is not ("ToList()" or "ToArray()"),
        "SA" => terminal != "Last()",
        "SP" => terminal is not ("Last()" or "First()"),
        _ => true,
    };

    public ThrowRow Row() => new(
        string.Join(' ', Terminal, List ? "list" : "array", Layout, InTerminal ? "terminal throws" : "Select throws"),
        Layout.Length + 1,
        Methods() + Make());

    private string Root(string element) => List ? "List<" + element + ">" : element + "[]";

    private string Methods()
    {
        var parameters = "<T>(" + Root("T") + " a" + Lambdas;
        var links = Layout.Select(Link).ToArray();
        var fluent = "a" + string.Concat(links.Select(link => "." + link.Name + "(" + link.Argument + ")"));
        var classic = links.Aggregate(
            "a", (input, link) => "Enumerable." + link.Name + "(" + input + ", " + link.Argument + ")");
        var open = Terminal.IndexOf('(', StringComparison.Ordinal);
        var argument = Terminal[(open + 1)..^1];
        return "    static void Fused" + parameters + " => _ = " + fluent + "." + Terminal + ";\n"
            + "    static void Linq" + parameters + " => _ = Enumerable." + Terminal[..open] + "(" + classic
            + (argument.Length == 0 ? string.Empty : ", " + argument) + ");\n";
    }

    private static (string Name, string Argument) Link(char link) => link switch
    {
        'W' => ("Where", "p"),
        'S' => ("Select", "s"),
        'T' => ("Take", "2"),
        'A' => ("Append", "7"),
        _ => ("Prepend", "7"),
    };

    private string Make()
    {
        const string Passed = "(a, p, s, r, m)";
        var argument = Terminal.Contains("(m)", StringComparison.Ordinal) ? 'm' : 'r';
        return "    public static Probe Make()\n    {\n"
            + "        " + Root("int") + " a = new " + Root("int") + " { 1, 2, 3 };\n"
            + "        Func<int, bool> p = x => true;\n"
            + "        Func<int, int> s = " + Lambda(0, !InTerminal, "x") + ";\n"
            + "        Func<int, bool> r = " + Lambda(1, InTerminal && argument == 'r', "true") + ";\n"
            + "        Func<int, int> m = " + Lambda(2, InTerminal && argument == 'm', "x") + ";\n"
            + "        return new Probe(() => Fused<int>" + Passed + ", () => Linq<int>" + Passed + ");\n    }\n";
    }

    private static string Lambda(int lambda, bool throws, string value) => throws
        ? "x => Calls.Hit(" + lambda + ") == 1 ? throw new InvalidOperationException(\"boom\") : " + value
        : "x => { Calls.Hit(" + lambda + "); return " + value + "; }";
}
