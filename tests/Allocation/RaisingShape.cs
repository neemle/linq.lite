namespace LinqLite.Integration.Tests;

// A layout spells its links: Where (W), Select (S) and their index overloads (X, Y).
internal sealed record RaisingShape(
    string Terminal,
    bool Takes,
    string Outcome,
    bool List,
    string Layout,
    bool Generic,
    string Element)
{
    public const string Empty = "empty";

    public const string NoneKept = "none kept";

    public const string Many = "many";

    public const string PastTheEnd = "past the end";

    public static readonly (string Terminal, bool Takes)[] Terminals =
    [
        ("First", false),
        ("First", true),
        ("Last", false),
        ("Last", true),
        ("Single", false),
        ("Single", true),
        ("SingleOrDefault", false),
        ("SingleOrDefault", true),
        ("ElementAt", false),
    ];

    public static readonly string[] Outcomes = [Empty, NoneKept, Many, PastTheEnd];

    public bool Raises => Outcome switch
    {
        Empty => RaisesOverNothing,
        NoneKept => Terminal is "First" or "Last" or "Single" && Drops,
        Many => Terminal is "Single" or "SingleOrDefault",
        _ => Terminal == "ElementAt",
    };

    private bool RaisesOverNothing => Terminal is "First" or "Last" or "Single" || Terminal == "ElementAt" && !List;

    private bool Drops => Takes || Layout.Contains('W') || Layout.Contains('X');

    public int Links => Layout.Length + 1;

    public string Name => string.Join(
        ' ', Terminal + (Takes ? "(q)" : string.Empty), Outcome, List ? "list" : "array", Layout,
        Generic ? "generic" : "closed", Element);

    public string Root(string element) => List ? "List<" + element + ">" : element + "[]";

    public string Parameters(string element) =>
        "(" + Root(element) + " a, Func<" + element + ", bool> w, Func<" + element + ", " + element + "> s, Func<"
        + element + ", bool> q, int i, Func<" + element + ", int, bool> x, Func<" + element + ", int, " + element
        + "> y)";

    public string Fluent
    {
        get => "a" + string.Concat(Layout.Select(link => "." + Method(link) + "(" + char.ToLowerInvariant(link) + ")"))
            + "." + Terminal + "(" + Argument + ")";
    }

    public string Classic
    {
        get
        {
            var links = Layout.Aggregate(
                "a",
                (text, link) => "Enumerable." + Method(link) + "(" + text + ", " + char.ToLowerInvariant(link) + ")");
            return "Enumerable." + Terminal + "(" + links + (Argument.Length == 0 ? string.Empty : ", " + Argument)
                + ")";
        }
    }

    private static string Method(char link) => link is 'W' or 'X' ? "Where" : "Select";

    private string Argument => Terminal == "ElementAt" ? "i" : Takes ? "q" : string.Empty;

    public string Methods(string generated, string linq)
    {
        var open = Generic ? "<T>" : string.Empty;
        return "    static void Fused" + open + Parameters(Generic ? "T" : generated) + " => _ = " + Fluent + ";\n\n"
            + "    static void Linq" + open + Parameters(Generic ? "T" : linq) + " => _ = " + Classic + ";\n\n";
    }

    public string Lambdas(string element, string side) =>
        "        Func<" + element + ", bool> w" + side + " = v => keep;\n"
        + "        Func<" + element + ", " + element + "> s" + side + " = v => v;\n"
        + "        Func<" + element + ", bool> q" + side + " = v => keep;\n"
        + "        Func<" + element + ", int, bool> x" + side + " = (v, at) => keep;\n"
        + "        Func<" + element + ", int, " + element + "> y" + side + " = (v, at) => v;\n";

    public string Call(string name, string element, string side, bool raises)
    {
        var keep = raises && Outcome == NoneKept ? "false" : "true";
        var index = raises && Outcome == PastTheEnd ? "9" : "0";
        var items = (raises ? "raising" : "one") + side;
        return "() => { keep = " + keep + "; " + name + (Generic ? "<" + element + ">" : string.Empty) + "(" + items
            + ", w" + side + ", s" + side + ", q" + side + ", " + index + ", x" + side + ", y" + side + "); }";
    }

    public string Inputs(string element, string side, string one, string three) =>
        "        var raising" + side + " = " + Made(element, Outcome == Empty ? string.Empty : three) + ";\n"
        + "        var one" + side + " = " + Made(element, one) + ";\n";

    private string Made(string element, string items)
    {
        var array = "new " + element + "[] { " + items + " }";
        return List ? "new List<" + element + ">(" + array + ")" : array;
    }
}
