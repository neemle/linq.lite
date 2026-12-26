namespace LinqLite.Oracle;

// The element types the generated file cannot write (LINQ-382), and int as the writable root of a carried Select.
internal static class CarriedKinds
{
    private static readonly SpelledKind Carried = new("Anonymous")
    {
        Item = "v => new { V = v, S = \"s\" }",
        Key = "@.V",
        Selected = "new { V = @, T = \"t\" + @ }",
        SelectedKey = "@.V",
        Accumulator = "new { S = @ }",
        AccumulatorKey = "@.S",
        Result = "new { R = @ }",
        Narrows = true,
        Held = "Trace.Held(source)",
    };

    public static SpelledKind Anonymous => Carried;

    public static SpelledKind Written { get; } = Carried with
    {
        Name = "Written",
        Item = "v => v",
        Key = "@",
        Held = null,
    };

    public static SpelledKind RefStruct { get; } = Carried with
    {
        Name = "RefStruct",
        Item = "v => (Func<T, int>)(_ => v)",
        Key = "@(default!)",
        TypeParameter = "<T>",
        Constraint = " where T : allows ref struct",
        Instantiations = ["<int>(row)", "<ReadOnlySpan<char>>(row)"],
    };

    public static IReadOnlyList<SpelledKind> Unfound { get; } =
    [
        Carried with { Name = "FileClass", Item = "v => new FiledClass(v)" },
        Carried with { Name = "FileStruct", Item = "v => new FiledStruct(v)" },
        Carried with
        {
            Name = "PrivateClass",
            Item = "v => new Secret(v)",
            Members = Nested("sealed class"),
        },
        Carried with
        {
            Name = "PrivateStruct",
            Item = "v => new Secret(v)",
            Members = Nested("readonly struct"),
        },
        Carried with
        {
            Name = "GenericOfPrivate",
            Item = "v => new Carton<Secret>(v)",
            Members = "\n    private sealed class Secret\n    {\n    }\n",
        },
        Carried with
        {
            Name = "AnonymousOfTypeParameter",
            Item = "v => new { V = v, S = seed }",
            TypeParameter = "<T>",
            Parameters = ", T seed",
            Instantiations = ["<string>(row, \"seed\")", "<long>(row, 7L)"],
        },
    ];

    private static string Nested(string declaration) =>
        "\n    private " + declaration + " Secret(int v)\n    {\n        public int V => v;\n\n"
        + "        public override string ToString() => FormattableString.Invariant($\"secret {v}\");\n    }\n";
}
