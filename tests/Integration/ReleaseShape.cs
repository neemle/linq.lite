namespace LinqLite.Integration.Tests;

internal sealed record ReleaseShape(string Operators, string Terminal, bool OverList, bool Generic)
{
    public int Links => Operators.Length;

    public string Batch => (Generic ? "generic." : "closed.") + (OverList ? "list." : "array.") + Terminal;

    public string Name => Batch + "." + Operators;

    public string Element(int link) => Generic && !Operators[..link].Contains('S') ? "E" : "int";

    public string Declaration(int index) =>
        "static class S" + index + "\n{\n" + Run + Go + "}\n";

    public string Registration(int index) =>
        "P.Shape(\"" + Name + "\", \"" + Operators + "\", " + Flag(Terminal == "ToList") + ", "
        + Flag(Terminal == "Sum") + ", \"" + (Takes ? Method : string.Empty) + "\", S" + index + ".Go"
        + (Stops ? ", \"" + Terminal + "\"" : string.Empty) + ");";

    public bool Takes => Terminal.EndsWith("Predicate", StringComparison.Ordinal);

    public bool Stops => Terminal is "Any" or "First" or "FirstOrDefault";

    public string Method => Takes ? Terminal[..^"Predicate".Length] : Terminal;

    private string Run =>
        "    public static " + Result + " Run" + (Generic ? "<E>" : string.Empty) + "(" + Parameters + ")\n"
        + "        => a" + Chain + ";\n\n";

    private string Go =>
        "    public static string Go(R r, Delegate?[] d)\n"
        + "        => P.Fmt(Run" + (Generic ? "<int>" : string.Empty) + "(P." + (OverList ? "Lst" : "Arr") + "(r)"
        + string.Concat(Enumerable.Range(0, Links).Select(Cast))
        + (Takes ? ", (Func<int, bool>)d[" + Links + "]!" : string.Empty)
        + "));\n";

    private string Result => Terminal switch
    {
        "ToList" => "List<" + Element(Links) + ">",
        "First" => Element(Links),
        "FirstOrDefault" => Element(Links) + (Generic && Element(Links) == "E" ? "?" : string.Empty),
        _ => Method is "Any" or "All" ? "bool" : "int",
    };

    private string Parameters =>
        (OverList ? "List<" + Element(0) + ">" : Element(0) + "[]") + " a"
        + string.Concat(Enumerable.Range(0, Links).Select(Parameter))
        + (Takes ? ", Func<" + Element(Links) + ", bool> dT" : string.Empty);

    private string Cast(int link) => ", (" + DelegateType(link, "int") + ")d[" + link + "]!";

    private string Parameter(int link) => ", " + DelegateType(link, Element(link)) + " d" + link;

    private string Chain =>
        string.Concat(Enumerable.Range(0, Links).Select(link => "." + OperatorName(link) + "(d" + link + ")"))
        + "." + Method + (Takes ? "(dT)" : "()");

    private string OperatorName(int link) => Operators[link] == 'W' ? "Where" : "Select";

    private string DelegateType(int link, string element) =>
        "Func<" + element + ", " + (Operators[link] == 'W' ? "bool" : "int") + ">";

    private static string Flag(bool value) => value ? "true" : "false";
}
