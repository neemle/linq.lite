using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One call site and one way an exception leaves it, as a row of ThrowComparison: the direct sites, and the generic
// sites behind a Select whose terminal is stepped. A generic site is generic in its element.
internal sealed record DirectSiteShape(
    TerminalKind Kind,
    DirectSiteOutcome Outcome,
    bool List,
    string Layout,
    bool Generic,
    string Element)
{
    private const string Boom = "throw new InvalidOperationException(\"boom\")";

    public ThrowRow Row(bool unoptimised)
    {
        var name = string.Join(
            ' ', Kind, Outcome.Name, List ? "list" : "array", Layout, Generic ? "generic" : "closed", Element);
        return new ThrowRow(name, Layout.Length + 1, Methods() + Make(unoptimised && KeepsAFrame ? 1 : 0));
    }

    // The known limitation the owner accepted on LINQ-302 (2026-12-24): System.Linq ends its Aggregate by jumping into
    // the result selector (from the first call over reference types, which it ships precompiled), unoptimised code
    // cannot, so such a throw is read against System.Linq caught one frame further out. Every other row, and these
    // with tiered compilation off, is held to the call itself.
    private bool KeepsAFrame => Outcome.Throws == DirectSiteOutcome.Selector && Element != "int";

    private bool Fits => (!Outcome.NoneKept || Layout.Contains('W'))
        && (FirstLambda >= 0 || (Outcome.Throws != 0 && Outcome.Null != 0));

    private int FirstLambda => Layout.IndexOfAny(['W', 'S']);

    private string Type => Generic ? "T" : Element;

    private TerminalArgumentForm Form => TerminalForms.Argument(Kind);

    public static IEnumerable<DirectSiteShape> All() =>
        from kind in Enum.GetValues<TerminalKind>().Where(TerminalForms.OwnFrame)
        from outcome in DirectSiteOutcome.Of(kind)
        from list in new[] { false, true }
        from layout in DirectSiteLayouts.Of(list ? RootKind.List : RootKind.Array)
        from generic in new[] { false, true }
        where !generic || !layout.Contains('S') || Stepped(kind, layout)
        from element in DirectSiteLayouts.IsLong(layout) ? new[] { "int" } : ["int", "string"]
        select new DirectSiteShape(kind, outcome, list, layout, generic, element) into shape
        where shape.Fits
        select shape;

    // Behind a Select the accumulator of a seeded form names the element's type parameter; a Skip makes a window,
    // which has no stepped form.
    private static bool Stepped(TerminalKind kind, string layout) =>
        FormSignatures.Of(TerminalForms.Argument(kind)).TypeParameters.Count > 0 && !layout.Contains('K');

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

        (string, string) seed = (type, "seed");
        (string, string) func = ("Func<" + type + ", " + type + ", " + type + ">", "f");
        return Form switch
        {
            TerminalArgumentForm.Fold => [func],
            TerminalArgumentForm.SeededFold => [seed, func],
            TerminalArgumentForm.SelectedFold => [seed, func, ("Func<" + type + ", " + type + ">", "r")],
            _ => throw new NotSupportedException("No rows for " + Form + "."),
        };
    }

    private string Root(string element) => List ? "List<" + element + ">" : element + "[]";

    private string StageType(int at, string element) => Layout[at] switch
    {
        'K' => "int",
        'W' => "Func<" + element + ", bool>",
        _ => "Func<" + element + ", " + element + ">",
    };

    private string Methods()
    {
        var open = Generic ? "<T>" : string.Empty;
        var declared = open + "(" + string.Join(", ", Parameters().Select(item => item.Type + " " + item.Name)) + ")";
        var given = string.Join(", ", Arguments(Type).Select(item => item.Name));
        var stages = Layout
            .Select((link, at) => (Name: link == 'W' ? "Where" : link == 'S' ? "Select" : "Skip", Lambda: "d" + at))
            .ToList();
        var fluent = "a" + string.Concat(stages.Select(stage => "." + stage.Name + "(" + stage.Lambda + ")"));
        var classic = stages.Aggregate(
            "a", (input, stage) => "Enumerable." + stage.Name + "(" + input + ", " + stage.Lambda + ")");
        var method = TerminalForms.Method(Kind);
        return "    static void Fused" + declared + " => _ = " + fluent + "." + method + "(" + given + ");\n"
            + "    static void Linq" + declared + " => _ = Enumerable." + method + "(" + classic + ", " + given
            + ");\n";
    }

    private string Make(int further)
    {
        // A Skip of one leaves the three elements the throwing calls are counted over.
        var items = Element == "int" ? "1, 2, 3" : "\"a\", \"b\", \"c\"";
        if (Layout.Contains('K'))
        {
            items = (Element == "int" ? "0, " : "\"z\", ") + items;
        }

        var made = "new " + Root(Element) + " { " + (Outcome.Empty ? string.Empty : items) + " }";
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
        if (Layout[at] == 'K')
        {
            return "1";
        }

        var value = Layout[at] != 'W' ? "x" : Outcome.NoneKept ? "false" : "true";
        return Lambda(at == FirstLambda ? 0 : at, "x", value, 2);
    }

    private string Argument(string name) => name switch
    {
        "seed" => Element == "int" ? "100" : "\"s\"",
        "q" => Lambda(DirectSiteOutcome.Terminal, "x", Kind == TerminalKind.AnyPredicate ? "false" : "true", 3),
        "f" => Lambda(DirectSiteOutcome.Terminal, "(total, x)", "x", 2),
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
