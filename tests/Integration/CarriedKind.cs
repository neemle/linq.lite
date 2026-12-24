namespace LinqLite.Integration.Tests;

// An element type the generated file cannot write: five items with an int V, made inside the method Over.
internal sealed record CarriedKind(
    string Name,
    string Items,
    string Declarations = "",
    string TypeParameters = "",
    string Parameters = "",
    string Header = "",
    params string[] Arguments)
{
    public static readonly CarriedKind Anonymous = new(
        "anonymous", "new[] { " + Five("new { V = @, S = \"s@\" }") + " }");

    public static readonly CarriedKind AnonymousOfATypeParameter = new(
        "anonymous of a type parameter",
        "new[] { " + Five("new { V = @, S = seed }") + " }",
        TypeParameters: "<T>",
        Parameters: ", T seed",
        Arguments: [", \"seed\"", ", 7L"]);

    public static readonly CarriedKind AnonymousOfOneProperty = new(
        "anonymous of one property", "new[] { " + Five("new { V = @ }") + " }");

    public static readonly CarriedKind Class = new(
        "class", "new[] { " + Five("new Row(@)") + " }", "sealed record Row(int V);");

    public static readonly CarriedKind Struct = new(
        "struct", "new[] { " + Five("new Row(@)") + " }", "readonly record struct Row(int V, long W = 9);");

    public IEnumerable<string> Calls =>
        (Arguments.Length == 0 ? [string.Empty] : Arguments).Select(argument => "Rows.Over(n" + argument + ");");

    public override string ToString() => Name;

    public static string Five(string item) => string.Join(
        ", ", Enumerable.Range(1, 5).Select(value => item.Replace("@", value.ToString(), StringComparison.Ordinal)));
}
