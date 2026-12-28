using LinqLite.Emit;

namespace LinqLite.Oracle;

// A root typed IEnumerable<int> that a cast or an as proves to be an array or a list (LINQ-401).
internal static class ProvenShapes
{
    private static readonly (string Name, string Receiver)[] Forms =
    [
        ("Cast", "((IEnumerable<int>)source)"),
        ("As", "(source as IEnumerable<int>)!"),
        ("CastOfAs", "((IEnumerable<int>)(source as IEnumerable<int>)!)"),
    ];

    private static readonly (OperatorKind[] Path, TerminalKind Terminal)[] Chains =
    [
        ([OperatorKind.Where], TerminalKind.ToList),
        ([OperatorKind.Where], TerminalKind.Count),
        ([OperatorKind.Where], TerminalKind.FirstPredicate),
        ([OperatorKind.Where], TerminalKind.Contains),
        ([OperatorKind.Select], TerminalKind.Sum),
        ([OperatorKind.Select], TerminalKind.Max),
        ([OperatorKind.Where, OperatorKind.Select], TerminalKind.ToArray),
        ([OperatorKind.Select, OperatorKind.Where], TerminalKind.AggregateSeed),
    ];

    public static List<Shape> All() =>
    [
        .. from form in Forms
           let kind = new SpelledKind(form.Name) { Receiver = form.Receiver }
           from root in CorpusRoots.All
           from chain in Chains
           select SpelledShapes.At(kind, root, chain.Path, chain.Terminal),
    ];
}
