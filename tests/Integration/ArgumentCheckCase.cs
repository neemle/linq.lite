namespace LinqLite.Integration.Tests;

internal sealed record ArgumentCheckCase(
    string Operators,
    string Terminal,
    int NullLink,
    bool OverList = false,
    string Shape = "lambda")
{
    public const int Root = -1;

    public const string Lambda = "lambda";

    public static readonly string[] Shapes = [Lambda, "variable", "static-group", "capturing"];

    public static readonly string[] OperatorLists = ["W", "S", "WS", "WW", "SS", "WSS"];

    public static readonly string[] Terminals = ["Count", "Sum", "ToList"];

    public int Links => Operators.Length;

    public string ExpectedParamName =>
        NullLink == Root ? "source" : Operators[NullLink] == 'W' ? "predicate" : "selector";

    public int ArgumentsBeforeTheThrow => NullLink == Root ? 1 : NullLink;

    public string RootType => TypeOf(OverList);

    public string RootValue => ValueOf(OverList);

    public override string ToString() =>
        (Shape == Lambda ? string.Empty : Shape + ".")
        + (OverList ? "list." : string.Empty)
        + Operators + "." + Terminal + "." + (NullLink == Root ? "nullRoot" : "null" + ExpectedParamName + NullLink);

    public static string TypeOf(bool overList) => overList ? "List<int>" : "int[]";

    public static string ValueOf(bool overList) => overList ? "new() { 1, 2, 3, 4 }" : "{ 1, 2, 3, 4 }";

    public static IEnumerable<ArgumentCheckCase> All() =>
        from shape in Shapes
        from overList in new[] { false, true }
        from check in Over(overList, shape)
        select check;

    private static IEnumerable<ArgumentCheckCase> Over(bool overList, string shape) =>
        from operators in OperatorLists
        from terminal in Terminals
        from nullLink in Enumerable.Range(Root, operators.Length + 1)
        select new ArgumentCheckCase(operators, terminal, nullLink, overList, shape);
}
