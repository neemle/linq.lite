using System.Text;

namespace LinqLite.Integration.Tests;

internal sealed record AggregateShape(string Form, string Layout, bool Generic, bool OverList, AggregatePath Path)
{
    public const string Func = "func";

    public const string Seed = "seed";

    public const string Selector = "selector";

    public const string Open = "open";

    public const string OpenSelector = "openselector";

    public static readonly string[] Forms = [Func, Seed, Selector, Open, OpenSelector];

    public bool Fits => CanBeBuilt && ReachesOnlyItsOwnArguments;

    public string Name => string.Join(
        ' ', Form, Generic ? "generic" : "closed", OverList ? "list" : "array", Layout, Path.Name);

    public string Source(int index)
    {
        var open = Generic ? OpenAccumulator ? "<T, TAcc>" : "<T>" : string.Empty;
        return "static class S" + index + "\n{\n"
            + "    static int Fused" + open + Parameters + " =>\n        a" + Fluent + ".Aggregate(" + Terminal
            + ")" + Read + ";\n\n"
            + "    static int Linq" + open + Parameters + " =>\n        Enumerable.Aggregate(" + Static + ", "
            + Terminal + ")" + Read + ";\n\n"
            + Run();
    }

    private bool CanBeBuilt
    {
        get
        {
            var open = !OpenAccumulator || (Generic && !Layout.Any(LayoutLinks.Counts));
            var rejects = !Path.Rejects || Layout.Contains('W');
            // Behind a Select, a Skip reads the list by its live count: a lambda that adds to it never ends, in
            // System.Linq too.
            var changes = Path.Changes < 0 || (OverList && Layout != "SK");
            return open && rejects && changes;
        }
    }

    private bool ReachesOnlyItsOwnArguments
    {
        get
        {
            var link = Math.Max(Path.Missing, Math.Max(Path.Throws, Path.Changes));
            return link switch
            {
                AggregatePath.Terminal => true,
                AggregatePath.Result => Selects,
                AggregatePath.SeedExpression => Form != Func,
                _ => link < Layout.Length && (link < 0 || !LayoutLinks.Counts(Layout[link])),
            };
        }
    }

    private bool OpenAccumulator => Form is Open or OpenSelector;

    private bool Selects => Form is Selector or OpenSelector;

    private bool SeedThrows => Path.Throws == AggregatePath.SeedExpression;

    private string SeedArgument => SeedThrows ? "s()" : OpenAccumulator ? "seed" : "100";

    private string SeedParameter => SeedThrows
        ? ", Func<" + Accumulator + "> s"
        : OpenAccumulator ? ", TAcc seed" : string.Empty;

    private string SeedValue => SeedThrows ? ", s" : OpenAccumulator ? ", 100" : string.Empty;

    private string Read => Form == Open || (Form == Func && Element != "int") ? "!.GetHashCode()" : string.Empty;

    private string Closed => OverList ? "List<int>" : "int[]";

    private string Made => OverList
        ? "new List<int>(new int[" + Path.Elements + "])"
        : "new int[" + Path.Elements + "]";

    private string Fluent => LayoutLinks.Fluent(Layout);

    private string Static => LayoutLinks.Static(Layout, "a");

    private string Terminal => Form switch
    {
        Func => "f",
        _ when Selects => SeedArgument + ", f, r",
        _ => SeedArgument + ", f",
    };

    private string Element => Generic && !Layout.Contains('S') ? "T" : "int";

    private string Accumulator => Form switch
    {
        Func => Element,
        Open or OpenSelector => "TAcc",
        _ => "int",
    };

    private string Parameters
    {
        get
        {
            var root = Generic ? "T" : "int";
            var seen = false;
            var text = new StringBuilder((OverList ? "List<" + root + ">" : root + "[]") + " a");
            for (var at = 0; at < Layout.Length; at++)
            {
                var input = seen ? "int" : root;
                text.Append(", Func<" + input + ", " + (Layout[at] == 'W' ? "bool" : "int") + "> d" + at);
                seen |= Layout[at] == 'S';
            }

            text.Append(", Func<" + Accumulator + ", " + Element + ", " + Accumulator + "> f");
            text.Append(SeedParameter);
            text.Append(Selects ? ", Func<" + Accumulator + ", int> r" : string.Empty);
            return "(" + text + ")";
        }
    }

    private string Run()
    {
        var call = !Generic ? string.Empty : OpenAccumulator ? "<int, int>" : "<int>";
        var arguments = string.Concat(Enumerable.Range(0, Layout.Length).Select(at => ", d" + at)) + ", f"
            + SeedValue + (Selects ? ", r" : string.Empty);
        return "    public static void Run(string name)\n    {\n"
            + (Path.Throws >= 0 ? "        var n = 0;\n" : string.Empty)
            + "        " + Closed + " a = " + (Path.Missing == AggregatePath.Source ? "null!" : Made) + ";\n"
            + Lambdas()
            + "        Cost.Compare(\n            name,\n"
            + "            () => { " + Go("Fused" + call + "(a" + arguments + ")") + " },\n"
            + "            () => { " + Go("Linq" + call + "(a" + arguments + ")") + " });\n    }\n}\n";
    }

    private string Go(string invocation)
    {
        var reset = (Path.Throws >= 0 ? "n = 0; " : string.Empty)
            + (Path.Changes >= 0 ? "a = " + Made + "; " : string.Empty);
        return reset + (SeedThrows
            ? "try { return " + invocation + "; } finally { " + invocation + "; }"
            : "return " + invocation + ";");
    }

    private string Lambdas()
    {
        var text = new StringBuilder();
        for (var at = 0; at < Layout.Length; at++)
        {
            var output = Layout[at] == 'W' ? "bool" : "int";
            var kept = Path.Rejects ? "false" : "true";
            var body = Lambda(at, "x", Layout[at] == 'W' ? kept : "x");
            text.Append("        Func<int, " + output + "> d" + at + " = " + body + ";\n");
        }

        text.Append("        Func<int, int, int> f = " + Lambda(AggregatePath.Terminal, "(t, x)", "t * 31 + x")
            + ";\n");
        if (SeedThrows)
        {
            text.Append("        Func<int> s = " + Lambda(AggregatePath.SeedExpression, "()", "100") + ";\n");
        }

        return Selects
            ? text.Append("        Func<int, int> r = " + Lambda(AggregatePath.Result, "t", "t + 1") + ";\n").ToString()
            : text.ToString();
    }

    private string Lambda(int at, string parameters, string body)
    {
        const string Boom = "throw new InvalidOperationException(\"boom\")";
        if (Path.Missing == at)
        {
            return "null!";
        }

        if (Path.Throws == at)
        {
            var call = at is AggregatePath.Result or AggregatePath.SeedExpression ? "1" : "3";
            return parameters + " => ++n == " + call + " ? " + Boom + " : " + body;
        }

        return Path.Changes == at
            ? parameters + " => { a.Add(default); return " + body + "; }"
            : parameters + " => " + body;
    }
}
