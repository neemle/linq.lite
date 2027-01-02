using LinqLite.Emit;

namespace LinqLite.Oracle;

// Range and Repeat at a generic call site (LINQ-399): each runs for a value type, for string and for a class.
internal static class RootGenericShapes
{
    private static readonly SpelledKind Repeated = new("GenericRepeat")
    {
        Receiver = "Enumerable.Repeat(make(source[0]), source[1])",
        Witness = "Trace.Out(make)",
        Key = "key(@)",
        Selected = "make(@)",
        SelectedKey = "key(@)",
        TypeParameter = "<T>",
        Parameters = ", Func<int, T> make, Func<T, int> key",
        Instantiations = GenericShapes.Instantiations,
    };

    private static readonly SpelledKind Ranged = Repeated with
    {
        Name = "GenericRange",
        Receiver = "Enumerable.Range(source[0], source[1])",
        Witness = "source",
        Key = "@",
    };

    public static IReadOnlyList<Shape> All() =>
    [
        At(Repeated, RootKind.Repeat, TerminalKind.ToList),
        At(Repeated, RootKind.Repeat, TerminalKind.ToArray),
        At(Repeated, RootKind.Repeat, TerminalKind.ToList, OperatorKind.Select),
        At(Ranged, RootKind.Range, TerminalKind.ToList, OperatorKind.Select),
        At(Ranged, RootKind.Range, TerminalKind.ToArray, OperatorKind.Select),
        At(Ranged, RootKind.Range, TerminalKind.ToList, OperatorKind.Where, OperatorKind.Select),
        At(Ranged, RootKind.Range, TerminalKind.FirstOrDefaultPredicate, OperatorKind.Select),
    ];

    private static Shape At(SpelledKind kind, RootKind root, TerminalKind terminal, params OperatorKind[] path) =>
        SpelledShapes.At(kind, root, path, terminal);
}
