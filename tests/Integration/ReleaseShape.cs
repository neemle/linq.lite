namespace LinqLite.Integration.Tests;

internal sealed record ReleaseShape(string Operators, string Terminal, bool OverList, bool Generic)
{
    private static readonly string[] Finding =
    [
        "Any", "First", "FirstOrDefault", "Last", "LastOrDefault", "FirstPredicate", "FirstOrDefaultPredicate",
        "LastPredicate", "LastOrDefaultPredicate", "Single", "SingleOrDefault", "SinglePredicate",
        "SingleOrDefaultPredicate", "ElementAt", "ElementAtOrDefault", "Contains",
    ];

    private static readonly string[] Elements =
        ["First", "Last", "FirstPredicate", "LastPredicate", "Single", "SinglePredicate", "ElementAt", "Aggregate"];

    private static readonly string[] OrDefaults =
    [
        "FirstOrDefault", "LastOrDefault", "FirstOrDefaultPredicate", "LastOrDefaultPredicate", "SingleOrDefault",
        "SingleOrDefaultPredicate", "ElementAtOrDefault",
    ];

    public int Links => Operators.Length;

    public bool Windowed => Operators.Any(Counted);

    public bool Adds => Operators.Any(letter => letter is 'A' or 'P' or 'C' or 'L');

    public string Batch => (Generic ? "generic." : "closed.") + (OverList ? "list." : "array.") + Terminal
        + (ReleaseShapes.HoldsAnIndex(Operators) ? "." + Operators[0] : string.Empty);

    public string Name => Batch + "." + Operators;

    public string Element(int link) => Generic && !ReleaseShapes.Maps(Operators[..link]) ? "E" : "int";

    public string Declaration(int index) =>
        "static class S" + index + "\n{\n" + Run + Go + "}\n";

    public string Registration(int index) =>
        "P.Shape(\"" + Name + "\", \"" + Operators + "\", " + Flag(Pooled) + ", "
        + Flag(Terminal == "Sum") + ", \"" + Named + "\", S" + index + ".Go"
        + (Stops || Empties || Seeds ? ", \"" + Terminal + "\"" : string.Empty)
        + (OverList ? ", list: true" : string.Empty) + ");";

    public bool Pooled => Terminal is "ToList" or "ToArray";

    public bool Takes => Terminal.EndsWith("Predicate", StringComparison.Ordinal);

    public bool Folds => Terminal.StartsWith("Aggregate", StringComparison.Ordinal);

    public bool Selects => Terminal == "AggregateSelector";

    public bool Seeds => Folds && Terminal != "Aggregate";

    public int Delegates => Selects ? 2 : Takes || Folds ? 1 : 0;

    public bool Stops => Finding.Contains(Terminal);

    public bool Empties => Terminal is "Min" or "Max" or "Aggregate";

    public string Method => Takes ? Terminal[..^"Predicate".Length] : Folds ? "Aggregate" : Terminal;

    private string Named => Takes ? Method : Folds ? Terminal : string.Empty;

    private string Accumulator => Seeds ? "int" : Element(Links);

    private string FoldType => "Func<" + Accumulator + ", " + Element(Links) + ", " + Accumulator + ">";

    private string Run =>
        "    public static " + Result + " Run" + (Generic ? "<E>" : string.Empty) + "(" + Parameters + ")\n"
        + "        => " + (Terminal == "ToArray" ? "new " + Result + "(a" + Chain + ")" : "a" + Chain) + ";\n\n";

    private string Go =>
        "    public static string Go(R r, Delegate?[] d)\n"
        + "        => P.Fmt(Run" + (Generic ? "<int>" : string.Empty) + "(P." + (OverList ? "Lst" : "Arr") + "(r)"
        + string.Concat(Enumerable.Range(0, Links).Select(Cast))
        + (Takes ? ", (Func<int, bool>)d[" + Links + "]!" : string.Empty)
        + (Folds ? ", (Func<int, int, int>)d[" + Links + "]!" : string.Empty)
        + (Selects ? ", (Func<int, int>)d[" + (Links + 1) + "]!" : string.Empty)
        + "));\n";

    private string Result => Terminal is "ToList" or "ToArray" ? "List<" + Element(Links) + ">" : Returned;

    private string Returned => Elements.Contains(Terminal) ? Element(Links)
        : OrDefaults.Contains(Terminal) ? Element(Links) + Marked
        : Method is "Any" or "All" or "Contains" ? "bool" : "int";

    private string Marked => Generic && Element(Links) == "E" ? "?" : string.Empty;

    private string Parameters =>
        (OverList ? "List<" + Element(0) + ">" : Element(0) + "[]") + " a"
        + string.Concat(Enumerable.Range(0, Links).Select(Parameter))
        + (Takes ? ", Func<" + Element(Links) + ", bool> dT" : string.Empty)
        + (Folds ? ", " + FoldType + " dT" : string.Empty)
        + (Selects ? ", Func<int, int> dR" : string.Empty);

    private string Cast(int link) => ", (" + DelegateType(link, "int") + ")d[" + link + "]!";

    private string Parameter(int link) => ", " + DelegateType(link, Element(link)) + " d" + link;

    private string Chain =>
        string.Concat(Enumerable.Range(0, Links).Select(Link))
        + "." + Method + "(" + (Takes ? "dT" : Folds ? Folding : Argument) + ")";

    private string Folding => (Seeds ? "100, " : string.Empty) + "dT" + (Selects ? ", dR" : string.Empty);

    private string Argument => Terminal switch
    {
        "ElementAt" or "ElementAtOrDefault" => "0",
        "Contains" => Generic ? "(" + Element(Links) + ")(object)3" : "3",
        _ => string.Empty,
    };

    private static bool Counted(char letter) => letter is 'K' or 'T';

    // A count, an item and the one element of an array (C) or list (L) operand are int arguments, not delegates.
    private static bool Valued(char letter) => Counted(letter) || letter is 'A' or 'P' or 'C' or 'L';

    // A count or an item is written as a call, so that it is evaluated, and can throw, at its own link.
    private string Link(int link) => "." + OperatorName(link) + "(" + Operators[link] switch
    {
        'C' => "new[] { d" + link + "() }",
        'L' => "new List<int> { d" + link + "() }",
        _ => "d" + link + (Valued(Operators[link]) ? "()" : string.Empty),
    } + ")";

    private string OperatorName(int link) => Operators[link] switch
    {
        'W' or 'X' => "Where",
        'S' or 'Y' => "Select",
        'K' => "Skip",
        'A' => "Append",
        'P' => "Prepend",
        'C' or 'L' => "Concat",
        _ => "Take",
    };

    private string DelegateType(int link, string element) => Valued(Operators[link])
        ? "Func<int>"
        : "Func<" + element + (Operators[link] is 'X' or 'Y' ? ", int" : string.Empty) + ", "
            + (Operators[link] is 'W' or 'X' ? "bool" : "int") + ">";

    private static string Flag(bool value) => value ? "true" : "false";
}
