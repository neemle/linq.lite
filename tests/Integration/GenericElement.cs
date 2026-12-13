namespace LinqLite.Integration.Tests;

internal sealed record GenericElement(
    string Name,
    string Type,
    string[] Values,
    string Predicate,
    string Same,
    string ToInt,
    string ToOther,
    string Declarations = "",
    bool Covariant = false)
{
    public string ArrayType => Covariant ? "string" : Type;

    public string Defaulted => Name is "string" or "object" ? Type + "?" : Type;

    public string Arguments(GenericShape shape) =>
        Covariant ? (shape.Second ? "<object, string>" : "<object>") : string.Empty;

    public IEnumerable<string> Take(int length) =>
        Enumerable.Range(0, length).Select(index => Values[index % Values.Length]);

    public string Declaration(bool overList, int length)
    {
        var items = string.Join(", ", Take(length));
        return overList
            ? "List<" + Type + "> a = new() { " + items + " };"
            : ArrayType + "[] a = { " + items + " };";
    }

    public override string ToString() => Name;
}
