using LinqLite.Emit;

namespace LinqLite.Oracle;

// Short chains the table and the covering families write another path or another terminal for: a Take first, and a
// link that adds elements at every place of a chain and beside another such link.
internal static class ShortShapes
{
    private static readonly OperatorKind[] Plain = [OperatorKind.Where, OperatorKind.Select];

    private static readonly OperatorKind[] AfterATake = [.. Plain, OperatorKind.Skip, OperatorKind.Take];

    public static List<Shape> All() =>
    [
        .. from root in CorpusRoots.All
           from shape in Taken(root).Concat(Placed(root)).Concat(Paired(root))
           select shape,
    ];

    private static IEnumerable<Shape> Taken(RootKind root) =>
    [
        .. TerminalForms.Tabled.Select(terminal => new Shape(root, [OperatorKind.Take], terminal)),
        .. AfterATake.Select(op => new Shape(root, [OperatorKind.Take, op], TerminalKind.ToList)),
    ];

    private static IEnumerable<Shape> Placed(RootKind root) =>
        from wrapper in WrapperShapes.Wrappers
        from first in Plain
        from second in Plain
        from links in new WrapperLink[][]
        {
            [wrapper, new(first), new(second)],
            [new(first), wrapper, new(second)],
            [new(first), new(second), wrapper],
        }
        select WrapperShapes.Of(root, TerminalKind.ToList, links);

    private static IEnumerable<Shape> Paired(RootKind root) =>
        from first in WrapperShapes.Wrappers
        from second in WrapperShapes.Wrappers
        select WrapperShapes.Of(root, TerminalKind.ToList, first, second);
}
