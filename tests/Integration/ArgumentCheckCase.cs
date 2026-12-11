namespace LinqLite.Integration.Tests;

internal sealed record ArgumentCheckCase(string Operators, string Terminal, int NullLink)
{
    public const int Root = -1;

    public static readonly string[] OperatorLists = ["W", "S", "WS", "WW", "SS", "WSS"];

    public static readonly string[] Terminals = ["Count", "Sum", "ToList"];

    public int Links => Operators.Length;

    public string ExpectedParamName => NullLink == Root ? "source" : Operators[NullLink] == 'W' ? "predicate" : "selector";

    public int ArgumentsBeforeTheThrow => NullLink == Root ? 1 : NullLink;

    public override string ToString() => Operators + "." + Terminal + "." + (NullLink == Root ? "nullRoot" : "null" + ExpectedParamName + NullLink);

    public static IEnumerable<ArgumentCheckCase> All() =>
        from operators in OperatorLists
        from terminal in Terminals
        from nullLink in Enumerable.Range(Root, operators.Length + 1)
        select new ArgumentCheckCase(operators, terminal, nullLink);
}
