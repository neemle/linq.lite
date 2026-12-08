// Support types emitted next to the generated helpers, only when a helper uses them.
// They are compiled in an explicit nullable context whatever the project says (the generated file counts as generated code, which is oblivious by default), so they must be free of
// nullable warnings in a project that enables annotations and treats warnings as errors: the trial compilation of every site rejects a nullable warning (CS86xx) in them, and
// tests/StrictAudit/SupportProbe builds them through the real targets with Nullable and TreatWarningsAsErrors.
//
// Layout: this file holds the registry (which text a helper pulls in) and the test that decides it; the text of each support type is a constant in a file of its own,
//   GeneratedSupport.Grouping.cs     LinqLiteGroup, LinqLiteGrouping (with its partial array enumerator)   port of System.Linq Grouping.cs, PartialArrayEnumerator.cs
//   GeneratedSupport.Lookup.cs       LinqLiteLookup, LinqLiteEmptyLookup                                 port of System.Linq Lookup.cs
//   GeneratedSupport.ArrayBuilder.cs LinqLiteArrayBuilder                                                  the pooled growth buffer behind ToArray
//   GeneratedSupport.IntSet.cs       LinqLiteIntSet                                                        the bitmap set behind Union, Intersect, Except, Distinct and the GroupBy key counts
//   GeneratedSupport.IntTable.cs     LinqLiteIntTable                                                      the grouped layout behind Join over an int key
internal static partial class GeneratedSupport
{
    // A support type is emitted when a helper spells it (outside string and character literals); the text pulled in by one spelling can be several types that depend on each other, in the order they are declared.
    // The order of the entries is the order of the emitted text.
    private static readonly (string Spelling, string Text)[] Types =
    [
        ("global::LinqLiteGroup<", Group),
        ("global::LinqLiteLookup<", Grouping + " " + Lookup),
        ("global::LinqLiteEmptyLookup<", EmptyLookup),
        ("global::LinqLiteArrayBuilder<", ArrayBuilder),
        ("global::LinqLiteIntTable<", IntTable),
        ("global::LinqLiteIntSet", IntSet),
    ];

    // String and character literals (a user's own text, now that lambda bodies live in the helpers) are not code: a literal that spells a support type must not pull that type into the assembly.
    private static readonly System.Text.RegularExpressions.Regex Literals = new("@\"(?:[^\"]|\"\")*\"|\"(?:[^\"\\\\]|\\\\.)*\"|'(?:[^'\\\\]|\\\\.)+'", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    // The cheap test first (most helpers do not hold the spelling at all), the literal-free test only for the helpers that do.
    private static bool Uses(string helper, string spelling) => helper.Contains(spelling, StringComparison.Ordinal) && Literals.Replace(helper, "\"\"").Contains(spelling, StringComparison.Ordinal);

    internal static string For(IReadOnlyCollection<string> helpers)
    {
        var text = "";
        foreach (var (spelling, supportText) in Types)
            if (helpers.Any(h => Uses(h, spelling))) text += supportText + " ";
        // The helpers that follow keep the oblivious context they always had.
        return text.Length == 0 ? text : "\n#nullable enable\n" + text + "\n#nullable disable\n";
    }
}
