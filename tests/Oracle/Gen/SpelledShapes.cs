using LinqLite.Emit;

namespace LinqLite.Oracle;

// The shapes of a kind over both roots: each path with each terminal the unit table holds after it.
internal static class SpelledShapes
{
    public static IEnumerable<Shape> Over(
        SpelledKind kind,
        IReadOnlyList<OperatorKind[]> paths,
        IReadOnlyList<TerminalKind> terminals) =>
        from root in CorpusRoots.All
        from path in paths
        from terminal in terminals
        let shape = At(kind, root, path, terminal)
        where shape.Fold.Accepted
        select shape;

    public static Shape At(SpelledKind kind, RootKind root, OperatorKind[] path, TerminalKind terminal) =>
        new(root, path, terminal) { Kind = kind };
}
