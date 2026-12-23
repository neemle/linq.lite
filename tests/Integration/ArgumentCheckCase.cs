namespace LinqLite.Integration.Tests;

internal sealed record ArgumentCheckCase(
    string Operators,
    string Terminal,
    int NullLink,
    bool OverList = false,
    string Shape = CallShapes.LambdaName,
    bool Generic = false,
    bool AlsoNullTerminal = false)
{
    public const int Root = -1;

    public static readonly string[] Shapes =
        [.. CallShapes.All.Where(shape => shape.ArgumentChecked).Select(shape => shape.Name)];

    public static readonly string[] OperatorLists = ["W", "S", "WS", "WW", "SS", "WSS", "SW", "SWS", "WSW", "SWW"];

    public static readonly string[] Terminals =
        [
            "Count", "Sum", "ToList", "CountPredicate", "AnyPredicate", "AllPredicate", "Any", "First",
            "FirstOrDefault", "Last", "LastOrDefault", "FirstPredicate", "FirstOrDefaultPredicate", "LastPredicate",
            "LastOrDefaultPredicate", "Single", "SingleOrDefault", "SinglePredicate", "SingleOrDefaultPredicate",
            "ElementAt", "ElementAtOrDefault", "Contains", "ToArray", "Min", "Max", "Aggregate", "AggregateSeed",
            "AggregateSelector",
        ];

    public int Links => Operators.Length;

    public bool HasTerminalArgument => TerminalArguments(Terminal) > 0;

    public bool Folds => IsFold(Terminal);

    public bool Seeds => Folds && Terminal != "Aggregate";

    public bool Selects => Terminal == "AggregateSelector";

    public string Method => Folds ? "Aggregate"
        : HasTerminalArgument ? Terminal[..^"Predicate".Length] : Terminal;

    public int Arguments => Links + (HasTerminalArgument ? 1 : 0);

    public bool IsPredicate(int link) => link == Links || Operators[link] == 'W';

    public string ExpectedParamName =>
        NullLink == Root ? "source" : NullLink >= Links ? TerminalParamName
        : Operators[NullLink] == 'W' ? "predicate" : "selector";

    private string TerminalParamName => NullLink > Links ? "resultSelector" : Folds ? "func" : "predicate";

    public int ArgumentsBeforeTheThrow => NullLink == Root ? 1 : NullLink;

    public string RootType => TypeOf(OverList);

    public string RootValue => ValueOf(OverList);

    public string Element => Generic ? "E" : "int";

    public string ElementAt(int link) => Generic && !Operators[..link].Contains('S') ? "E" : "int";

    public string ParameterType => OverList ? "List<" + Element + ">" : Element + "[]";

    public override string ToString() =>
        (Generic ? "generic." : string.Empty)
        + (Shape == CallShapes.LambdaName ? string.Empty : Shape + ".")
        + (OverList ? "list." : string.Empty)
        + Operators + "." + Terminal + "." + (NullLink == Root ? "nullRoot" : "null" + ExpectedParamName + NullLink)
        + (AlsoNullTerminal ? ".andNullTerminal" : string.Empty);

    private static bool IsFold(string terminal) => terminal.StartsWith("Aggregate", StringComparison.Ordinal);

    private static int TerminalArguments(string terminal) =>
        terminal == "AggregateSelector" ? 2
        : IsFold(terminal) || terminal.EndsWith("Predicate", StringComparison.Ordinal) ? 1 : 0;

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
        where !generic || !ReleaseShapes.OverInt(terminal) || operators.Contains('S')
        let takes = TerminalArguments(terminal) > 0
        from nullLink in Enumerable.Range(Root, operators.Length + 1 + TerminalArguments(terminal))
        from both in takes ? new[] { false, true } : [false]
        where !both || nullLink < operators.Length
        select new ArgumentCheckCase(operators, terminal, nullLink, overList, shape, generic, both);
}
