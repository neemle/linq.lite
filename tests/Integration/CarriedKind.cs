namespace LinqLite.Integration.Tests;

// An element type the generated file cannot write: five items with an int V, made inside the method Over.
internal sealed record CarriedKind(
    string Name,
    string Items,
    string Declarations = "",
    string TypeParameters = "",
    string Parameters = "",
    string Header = "",
    string Found = "Contains(one)",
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

    public static readonly CarriedKind FileLocalClass = new(
        "file-local class", "new[] { " + Five("new Hidden(@)") + " }", "file sealed class Hidden" + Body);

    public static readonly CarriedKind FileLocalStruct = new(
        "file-local struct", "new[] { " + Five("new Hidden(@)") + " }", "file struct Hidden" + Body);

    public static readonly CarriedKind PrivateClass = new(
        "private nested class", "new[] { " + Five("new Hidden(@)") + " }", "static partial class Rows\n{\n"
            + "private sealed class Hidden" + Body + "\n}");

    public static readonly CarriedKind PrivateStruct = new(
        "private nested struct", "new[] { " + Five("new Hidden(@)") + " }", "static partial class Rows\n{\n"
            + "private readonly struct Hidden" + Body + "\n}");

    public static readonly CarriedKind GenericOfAPrivateType = new(
        "generic type of a private type", "new[] { " + Five("new Box<Hidden>(@)") + " }",
        "sealed record Box<T>(int V);\nstatic partial class Rows\n{\nprivate sealed class Hidden\n{\n}\n}");

    public static readonly CarriedKind NestedInAGenericOfAPrivateType = new(
        "type nested in a generic type of a private type", "new[] { " + Five("new Outer<Hidden>.Inner(@)") + " }",
        "static class Outer<T>\n{\npublic sealed record Inner(int V);\n}\n"
            + "static partial class Rows\n{\nprivate sealed class Hidden\n{\n}\n}");

    public static readonly CarriedKind ObsoleteStruct = new(
        "obsolete struct", "new[] { " + Five("new Old(@)") + " }", "[Obsolete]\nreadonly struct Old" + Body,
        Header: "#pragma warning disable CS0612");

    public static readonly CarriedKind OneElementTuple = new(
        "one-element tuple of a private struct",
        "new[] { " + Five("ValueTuple.Create(new Hidden(@))") + " }",
        "static partial class Rows\n{\nprivate readonly struct Hidden" + Body + "\n}");

    public static readonly CarriedKind Dynamic = new(
        "dynamic",
        "new dynamic[] { " + Five("new Row(@)") + " }",
        "sealed record Row(int V);",
        Found: "Contains<dynamic>((object)one)");

    private const string Body = "(int v)\n{\npublic int V => v;\n\n"
        + "public override string ToString() => \"hidden \" + v;\n}";

    public IEnumerable<string> Calls =>
        (Arguments.Length == 0 ? [string.Empty] : Arguments).Select(argument => "Rows.Over(n" + argument + ");");

    public override string ToString() => Name;

    public static string Five(string item) => string.Join(
        ", ", Enumerable.Range(1, 5).Select(value => item.Replace("@", value.ToString(), StringComparison.Ordinal)));
}
