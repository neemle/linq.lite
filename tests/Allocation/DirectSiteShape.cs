using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One call site and one way an exception leaves it: direct sites, and generic sites behind a Select.
internal sealed record DirectSiteShape(
    TerminalKind Kind,
    DirectSiteOutcome Outcome,
    bool List,
    string Layout,
    bool Generic,
    string Element,
    bool ClosedAccumulator = false,
    char Hollow = DirectSiteLayouts.Whole)
{
    private static readonly Dictionary<char, string> Operators = new()
    {
        ['W'] = "Where",
        ['X'] = "Where",
        ['S'] = "Select",
        ['Y'] = "Select",
        ['K'] = "Skip",
        ['T'] = "Take",
        ['A'] = "Append",
        ['P'] = "Prepend",
        ['C'] = "Concat",
        ['L'] = "Concat",
    };

    private const string Boom = "throw new InvalidOperationException(\"boom\")";

    public ThrowRow Row(bool unoptimised)
    {
        var name = string.Join(
            ' ', Kind, Outcome.Name, List ? "list" : "array", Layout, Generic ? "generic" : "closed", Element,
            ClosedAccumulator ? "closed accumulator" : string.Empty,
            Hollow == DirectSiteLayouts.Whole ? string.Empty : "empty " + Hollow);
        return new ThrowRow(name, Layout.Length + 1, Methods() + Make(unoptimised && KeepsAFrame ? 1 : 0));
    }

    private bool KeepsAFrame => Outcome.Throws == DirectSiteOutcome.Selector && Element != "int"
        && !ClosedAccumulator;

    // A chain that adds an item is never empty, so its terminal has nothing to raise for.
    private bool Fits => (!Outcome.NoneKept || Layout.Any(Filters))
        && (FirstLambda >= 0 || (Outcome.Throws != 0 && Outcome.Null != 0))
        && !(Outcome.Name.StartsWith("raises", StringComparison.Ordinal) && Layout.IndexOfAny(['A', 'P']) >= 0)
        && (Hollow == DirectSiteLayouts.Whole || LeavesOverOneSide);

    private bool LeavesOverOneSide => !Outcome.Empty
        && !(Outcome.Throws == 0 && Hollow == DirectSiteLayouts.Root && FirstLambda < Layout.IndexOfAny(['C', 'L']));

    private int FirstLambda => Layout.IndexOfAny(['W', 'X', 'S', 'Y']);

    private static bool Filters(char link) => link is 'W' or 'X';

    private string Type => Generic ? "T" : Element;

    private TerminalArgumentForm Form => TerminalForms.Argument(Kind);

    public static IEnumerable<DirectSiteShape> All() =>
        from kind in TerminalForms.Tabled.Where(TerminalForms.OwnFrame)
        from outcome in DirectSiteOutcome.Of(kind)
        from list in new[] { false, true }
        from layout in DirectSiteLayouts.Of(list ? RootKind.List : RootKind.Array)
        from generic in new[] { false, true }
        where !generic || !layout.Contains('S') || NamesItsAccumulator(kind)
        from element in DirectSiteLayouts.IsLong(layout) ? new[] { "int" } : ["int", "string"]
        select new DirectSiteShape(kind, outcome, list, layout, generic, element) into shape
        where shape.Fits
        select shape;

    // Closed sites, and the generic site of an index form of Where, which is a direct site too.
    public static IEnumerable<DirectSiteShape> Added() =>
        from kind in TerminalForms.Tabled.Where(TerminalForms.OwnFrame)
        from outcome in DirectSiteOutcome.Of(kind)
        from list in new[] { false, true }
        from layout in DirectSiteLayouts.Added
        from generic in layout == "X" ? new[] { false, true } : [false]
        from element in new[] { "int", "string" }
        select new DirectSiteShape(kind, outcome, list, layout, generic, element) into shape
        where shape.Fits
        select shape;

    // Concat with one side empty, which System.Linq answers with the other side itself.
    public static IEnumerable<DirectSiteShape> OneSided() =>
        from kind in TerminalForms.Tabled.Where(TerminalForms.OwnFrame)
        from outcome in DirectSiteOutcome.Of(kind)
        from side in DirectSiteLayouts.Sides
        from layout in DirectSiteLayouts.Joined
        from element in layout.Length == 1 ? new[] { "int", "string" } : ["int"]
        select new DirectSiteShape(
            kind, outcome, side.List, layout.Replace('C', side.Operand), false, element, Hollow: side.Hollow)
            into shape
        where shape.Fits
        select shape;

    public static IEnumerable<DirectSiteShape> BehindSelect() =>
        from kind in TerminalForms.Tabled.Where(TerminalForms.OwnFrame)
        from outcome in DirectSiteOutcome.Of(kind)
        from list in new[] { false, true }
        from layout in DirectSiteLayouts.BehindSelect
        from element in DirectSiteLayouts.IsLong(layout) ? new[] { "int" } : ["int", "string"]
        select new DirectSiteShape(kind, outcome, list, layout, true, element, NamesItsAccumulator(kind)) into shape
        where shape.Fits
        select shape;

    private static bool NamesItsAccumulator(TerminalKind kind) =>
        FormSignatures.Of(TerminalForms.Argument(kind)).TypeParameters.Count > 0;

    private IEnumerable<(string Type, string Name)> Parameters()
    {
        yield return (Root(Type), "a");
        for (var at = 0; at < Layout.Length; at++)
        {
            yield return (StageType(at, Type), "d" + at);
        }

        foreach (var argument in Arguments(Type))
        {
            yield return argument;
        }
    }

    private IEnumerable<(string Type, string Name)> Arguments(string type)
    {
        if (Form == TerminalArgumentForm.Predicate)
        {
            return [("Func<" + type + ", bool>", "q")];
        }

        var total = ClosedAccumulator ? "long" : type;
        (string, string) seed = (total, "seed");
        (string, string) func = ("Func<" + total + ", " + type + ", " + total + ">", "f");
        return Form switch
        {
            TerminalArgumentForm.Fold => [func],
            TerminalArgumentForm.SeededFold => [seed, func],
            TerminalArgumentForm.SelectedFold => [seed, func, ("Func<" + total + ", " + total + ">", "r")],
            _ => throw new NotSupportedException("No rows for " + Form + "."),
        };
    }

    private string Root(string element) => List ? "List<" + element + ">" : element + "[]";

    private string StageType(int at, string element) => Layout[at] switch
    {
        'K' or 'T' => "int",
        'A' or 'P' => element,
        'C' => element + "[]",
        'L' => "List<" + element + ">",
        'W' => "Func<" + element + ", bool>",
        'X' => "Func<" + element + ", int, bool>",
        'Y' => "Func<" + element + ", int, " + element + ">",
        _ => "Func<" + element + ", " + element + ">",
    };

    private string Methods()
    {
        var open = Generic ? "<T>" : string.Empty;
        var declared = open + "(" + string.Join(", ", Parameters().Select(item => item.Type + " " + item.Name)) + ")";
        var given = string.Join(", ", Arguments(Type).Select(item => item.Name));
        var stages = Layout.Select((link, at) => (Name: Operator(link), Lambda: "d" + at)).ToList();
        var fluent = "a" + string.Concat(stages.Select(stage => "." + stage.Name + "(" + stage.Lambda + ")"));
        var classic = stages.Aggregate(
            "a", (input, stage) => "Enumerable." + stage.Name + "(" + input + ", " + stage.Lambda + ")");
        var method = TerminalForms.Method(Kind);
        return "    static void Fused" + declared + " => _ = " + fluent + "." + method + "(" + given + ");\n"
            + "    static void Linq" + declared + " => _ = Enumerable." + method + "(" + classic + ", " + given
            + ");\n";
    }

    private static string Operator(char link) => Operators[link];

    private string Items => Element == "int" ? "1, 2, 3" : "\"a\", \"b\", \"c\"";

    private string Make(int further)
    {
        var items = Items;
        if (Layout.Contains('K'))
        {
            items = (Element == "int" ? "0, " : "\"z\", ") + items;
        }

        var made = "new " + Root(Element) + " { " + (Bare(DirectSiteLayouts.Root) ? string.Empty : items) + " }";
        var lines = new List<string>
        {
            Root(Element) + " a = " + (Outcome.Null == DirectSiteOutcome.Source ? "null!" : made),
        };
        for (var at = 0; at < Layout.Length; at++)
        {
            lines.Add(StageType(at, Element) + " d" + at + " = " + Stage(at));
        }

        lines.AddRange(Arguments(Element).Select(item => item.Type + " " + item.Name + " = " + Argument(item.Name)));
        var call = (Generic ? "<" + Element + ">" : string.Empty)
            + "(" + string.Join(", ", Parameters().Select(item => item.Name)) + ")";
        return "    public static Probe Make()\n    {\n"
            + string.Concat(lines.Select(line => "        " + line + ";\n"))
            + "        return new Probe(() => Fused" + call + ", () => Linq" + call + ", " + further + ");\n    }\n";
    }

    private string Stage(int at)
    {
        return Layout[at] switch
        {
            'K' => "1",
            'T' => "3",
            'A' or 'P' => Element == "int" ? "4" : "\"d\"",
            'C' or 'L' => "new " + StageType(at, Element) + " { "
                + (Bare(DirectSiteLayouts.Operand) ? string.Empty : Items) + " }",
            _ => StageLambda(at),
        };
    }

    private bool Bare(char side) => Outcome.Empty || Hollow == side;

    private string StageLambda(int at)
    {
        var value = !Filters(Layout[at]) ? "x" : Outcome.NoneKept ? "false" : "true";
        return Lambda(at == FirstLambda ? 0 : at, Layout[at] is 'X' or 'Y' ? "(x, i)" : "x", value, 2);
    }

    private string Argument(string name) => name switch
    {
        "seed" => ClosedAccumulator || Element == "int" ? "100" : "\"s\"",
        "q" => Lambda(DirectSiteOutcome.Terminal, "x", Kind == TerminalKind.AnyPredicate ? "false" : "true", 3),
        "f" => Lambda(DirectSiteOutcome.Terminal, "(total, x)", ClosedAccumulator ? "total" : "x", 2),
        _ => Lambda(DirectSiteOutcome.Selector, "total", "total", 1),
    };

    private string Lambda(int lambda, string parameters, string value, int throwingCall)
    {
        if (Outcome.Null == lambda)
        {
            return "null!";
        }

        var hit = "Calls.Hit(" + lambda + ")";
        return Outcome.Throws == lambda
            ? parameters + " => " + hit + " == " + throwingCall + " ? " + Boom + " : " + value
            : parameters + " => { " + hit + "; return " + value + "; }";
    }
}
