namespace LinqLite.Integration.Tests;

internal sealed record ArgumentCheckCase(
    string Operators,
    string Terminal,
    int NullLink,
    bool OverList = false,
    string Shape = "lambda",
    bool Generic = false)
{
    public const int Root = -1;

    public const string Lambda = "lambda";

    public static readonly string[] Shapes = [Lambda, "variable", "static-group", "capturing"];

    public static readonly string[] OperatorLists = ["W", "S", "WS", "WW", "SS", "WSS", "SW", "SWS", "WSW", "SWW"];

    public static readonly string[] Terminals = ["Count", "Sum", "ToList"];

    public int Links => Operators.Length;

    public string ExpectedParamName =>
        NullLink == Root ? "source" : Operators[NullLink] == 'W' ? "predicate" : "selector";

    public int ArgumentsBeforeTheThrow => NullLink == Root ? 1 : NullLink;

    public string RootType => TypeOf(OverList);

    public string RootValue => ValueOf(OverList);

    public string Element => Generic ? "E" : "int";

    public string ElementAt(int link) => Generic && !Operators[..link].Contains('S') ? "E" : "int";

    public string ParameterType => OverList ? "List<" + Element + ">" : Element + "[]";

    public override string ToString() =>
        (Generic ? "generic." : string.Empty)
        + (Shape == Lambda ? string.Empty : Shape + ".")
        + (OverList ? "list." : string.Empty)
        + Operators + "." + Terminal + "." + (NullLink == Root ? "nullRoot" : "null" + ExpectedParamName + NullLink);

    public static string TypeOf(bool overList) => overList ? "List<int>" : "int[]";

    public static string ValueOf(bool overList) => overList ? "new() { 1, 2, 3, 4 }" : "{ 1, 2, 3, 4 }";

    public static IEnumerable<ArgumentCheckCase> All() =>
        from shape in Shapes
        from overList in new[] { false, true }
        from check in Over(overList, shape, OperatorLists, false)
        select check;

    public static IEnumerable<ArgumentCheckCase> AllGeneric() =>
        from shape in Shapes
        from overList in new[] { false, true }
        from check in Over(overList, shape, OperatorLists, true)
        select check;

    private static IEnumerable<ArgumentCheckCase> Over(bool overList, string shape, string[] lists, bool generic) =>
        from operators in lists
        from terminal in Terminals
        where !generic || terminal != "Sum" || operators.Contains('S')
        from nullLink in Enumerable.Range(Root, operators.Length + 1)
        select new ArgumentCheckCase(operators, terminal, nullLink, overList, shape, generic);
}
