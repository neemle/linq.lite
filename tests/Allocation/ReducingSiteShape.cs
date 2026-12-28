using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// A reducing terminal with an own frame, whose lambda or comparer throws or is null, over the links of DirectSiteShape.
internal sealed record ReducingSiteShape(
    TerminalKind Kind,
    bool List,
    string Layout,
    char Hollow,
    bool Null)
{
    private const string Hit = "if (Calls.Hit(9) == 2) throw new InvalidOperationException(\"boom\"); ";

    private static readonly string[] Links = ["W", "S", "WS", "K", "T", "A", "P", "C", "L", "SC", "X", "Y"];

    private static readonly string[] Joined = ["C", "CS", "CA"];

    private static readonly Dictionary<char, string> Methods = new()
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

    private static readonly (string Type, string Value) Order = ("IComparer<int>", "new Ordered()");

    private static readonly Dictionary<TerminalKind, (string Type, string Value)[]> Arguments = new()
    {
        [TerminalKind.LongCountPredicate] = [Function("bool", "true")],
        [TerminalKind.SumSelector] = [Function("int", "x")],
        [TerminalKind.AverageSelector] = [Function("int", "x")],
        [TerminalKind.MinSelector] = [Function("int", "x")],
        [TerminalKind.MaxSelector] = [Function("int", "x")],
        [TerminalKind.MinElement] = [],
        [TerminalKind.MaxElement] = [],
        [TerminalKind.MinComparer] = [Order],
        [TerminalKind.MaxComparer] = [Order],
        [TerminalKind.MinProjected] = [Function("string", "\"a\"")],
        [TerminalKind.MaxProjected] = [Function("string", "\"a\"")],
        [TerminalKind.MinBy] = [Function("int", "x")],
        [TerminalKind.MaxBy] = [Function("int", "x")],
        [TerminalKind.MinByComparer] = [("Func<int, int>", "x => x"), Order],
        [TerminalKind.MaxByComparer] = [("Func<int, int>", "x => x"), Order],
        [TerminalKind.ContainsComparer] = [("int", "77"), ("IEqualityComparer<int>", "new Equated()")],
    };

    private const string Types = """
            public sealed class Ordered : IComparer<int>
            {
                public int Compare(int a, int b) { HIT return a.CompareTo(b); }
            }

            public sealed class Equated : IEqualityComparer<int>
            {
                public bool Equals(int a, int b) { HIT return a == b; }
                public int GetHashCode(int a) => a;
            }

            public sealed class Item : IComparable<Item>
            {
                public int CompareTo(Item? other) { HIT return 0; }
            }

        """;

    private string Element => Kind is TerminalKind.MinElement or TerminalKind.MaxElement ? "Item" : "int";

    public static IEnumerable<TerminalKind> Flagged =>
        Enum.GetValues<TerminalKind>().Where(kind => TerminalForms.OwnFrame(kind) && TerminalForms.Reduces(kind));

    public static IEnumerable<ReducingSiteShape> OneSided() =>
        from kind in Flagged
        from side in DirectSiteLayouts.Sides
        from layout in Joined
        from absent in Nulls(kind)
        select new ReducingSiteShape(kind, side.List, layout.Replace('C', side.Operand), side.Hollow, absent);

    public static IEnumerable<ReducingSiteShape> Whole() =>
        from kind in Flagged
        from list in new[] { false, true }
        from layout in Links
        from absent in Nulls(kind)
        select new ReducingSiteShape(kind, list, layout, DirectSiteLayouts.Whole, absent);

    private static bool[] Nulls(TerminalKind kind) => Arguments[kind].Any(IsFunction) ? [false, true] : [false];

    public ThrowRow Row()
    {
        var how = Null ? "null lambda" : "throws";
        var name = string.Join(' ', Kind, how, List ? "list" : "array", Layout, "empty", Hollow);
        return new ThrowRow(name, Layout.Length + 1, Types.Replace("HIT ", Hit, StringComparison.Ordinal) + Members());
    }

    private static (string Type, string Value) Function(string result, string value) =>
        ("Func<int, " + result + ">", "x => { " + Hit + "return " + value + "; }");

    private static bool IsFunction((string Type, string Value) argument) =>
        argument.Type.StartsWith("Func", StringComparison.Ordinal);

    private string Members()
    {
        var given = Arguments[Kind];
        var root = List ? "List<" + Element + ">" : Element + "[]";
        List<(string Type, string Value)> all =
        [
            (root, Filled(root, DirectSiteLayouts.Root)),
            .. Layout.Select(Linked),
            .. given.Select(argument => Null && IsFunction(argument) ? (argument.Type, "null!") : argument),
        ];
        var declared = string.Join(", ", all.Select((argument, at) => argument.Type + " p" + at));
        var passed = string.Join(", ", all.Select((_, at) => "p" + at));
        var last = string.Join(", ", given.Select((_, at) => "p" + (at + 1 + Layout.Length)));
        var fluent = string.Concat(Layout.Select((link, at) => "." + Methods[link] + "(p" + (at + 1) + ")"));
        var classic = Enumerable.Range(0, Layout.Length).Aggregate(
            "p0", (input, at) => "Enumerable." + Methods[Layout[at]] + "(" + input + ", p" + (at + 1) + ")");
        var method = TerminalForms.Method(Kind);
        var after = last.Length == 0 ? string.Empty : ", " + last;
        return "    static void Fused(" + declared + ") => _ = p0" + fluent + "." + method + "(" + last + ");\n"
            + "    static void Linq(" + declared + ") => _ = Enumerable." + method + "(" + classic + after + ");\n"
            + "    public static Probe Make()\n    {\n"
            + string.Concat(all.Select((argument, at) =>
                "        " + argument.Type + " p" + at + " = " + argument.Value + ";\n"))
            + "        return new Probe(() => Fused(" + passed + "), () => Linq(" + passed + "));\n    }\n";
    }

    private (string Type, string Value) Linked(char link) => link switch
    {
        'W' => ("Func<" + Element + ", bool>", "x => true"),
        'X' => ("Func<" + Element + ", int, bool>", "(x, i) => true"),
        'S' => ("Func<" + Element + ", " + Element + ">", "x => x"),
        'Y' => ("Func<" + Element + ", int, " + Element + ">", "(x, i) => x"),
        'K' => ("int", "1"),
        'T' => ("int", "3"),
        'C' => (Element + "[]", Filled(Element + "[]", DirectSiteLayouts.Operand)),
        'L' => ("List<" + Element + ">", Filled("List<" + Element + ">", DirectSiteLayouts.Operand)),
        _ => (Element, Item(4)),
    };

    private string Filled(string type, char side) => "new " + type + " { "
        + (side == Hollow ? string.Empty : string.Join(", ", Enumerable.Range(1, 4).Select(Item))) + " }";

    private string Item(int at) => Element == "int"
        ? at.ToString(CultureInfo.InvariantCulture)
        : "new Item()";
}
