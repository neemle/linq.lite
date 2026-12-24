using LinqLite.Emit;

namespace LinqLite.Oracle;

// Length3 holds every link beside every wrapper; these sets add only what three links cannot show.
internal static class WrapperShapes
{
    private static readonly WrapperLink[] Wrappers =
    [
        new(OperatorKind.Append),
        new(OperatorKind.Prepend),
        new(OperatorKind.Concat, RootKind.Array),
        new(OperatorKind.Concat, RootKind.List),
    ];

    private static readonly WrapperLink[] Plain = [new(OperatorKind.Where), new(OperatorKind.Select)];

    private static readonly OperatorKind[] LongMix =
    [
        OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Prepend,
    ];

    private static readonly OperatorKind[][] Concatenated =
    [
        [OperatorKind.Concat, OperatorKind.Concat, OperatorKind.Concat, OperatorKind.Concat],
        [OperatorKind.Concat, OperatorKind.Append, OperatorKind.Concat, OperatorKind.Prepend],
        [OperatorKind.Prepend, OperatorKind.Concat, OperatorKind.Append, OperatorKind.Prepend, OperatorKind.Concat],
    ];

    public static bool Adds(OperatorKind op) => Wrappers.Any(wrapper => wrapper.Op == op);

    public static bool Builds(UnitKind kind) =>
        kind is UnitKind.AppendPrepend1 or UnitKind.AppendPrependN or UnitKind.Concat2
            or UnitKind.ConcatN;

    public static bool Holds(Shape shape) => shape.Operators.Any(Adds);

    public static bool IsTyped(Shape shape) => !Holds(shape) || shape.Operators.Count == 1;

    public static bool IsCycled(Shape shape, Domain start) =>
        !Holds(shape) || (start == Domain.Int && shape.Operators.Count <= 2);

    public static List<Shape> Orders() =>
    [
        .. from root in Enum.GetValues<RootKind>()
           from operators in ItemOrders(4)
           select new Shape(root, operators, TerminalKind.ToList),
        .. from root in Enum.GetValues<RootKind>()
           from terminal in Enum.GetValues<TerminalKind>()
           let shape = new Shape(root, LongMix, terminal)
           where shape.Fold.Accepted
           select shape,
        .. from root in Enum.GetValues<RootKind>()
           from operators in Concatenated
           from terminal in Enum.GetValues<TerminalKind>()
           from shape in new Shape(root, operators, terminal).Alternating()
           where shape.Fold.Accepted
           select shape,
    ];

    private static IEnumerable<OperatorKind[]> ItemOrders(int length) =>
        from bits in Enumerable.Range(0, 1 << length)
        select Enumerable.Range(0, length)
            .Select(link => (bits >> link & 1) == 0 ? OperatorKind.Append : OperatorKind.Prepend)
            .ToArray();

    public static List<Shape> Refused() =>
    [
        .. Cut().Where(shape => !shape.Fold.Accepted),
    ];

    // A skip-take over a wrapper takes no filter and no further part, also not with a lambda link between.
    private static IEnumerable<Shape> Cut() =>
        from root in Enum.GetValues<RootKind>()
        from wrapper in Wrappers
        from count in new WrapperLink[] { new(OperatorKind.Skip), new(OperatorKind.Take) }
        from after in new WrapperLink[] { new(OperatorKind.Where), new(OperatorKind.Append) }
        from links in Plain.Select(link => new[] { wrapper, link, count, after }).Prepend([wrapper, count, after])
        select Of(root, TerminalKind.ToList, links);

    private static Shape Of(RootKind root, TerminalKind terminal, params WrapperLink[] links) => new(
        root,
        [.. links.Select(link => link.Op)],
        terminal,
        Operands: [.. links.Where(link => link.Operand is not null).Select(link => link.Operand!.Value)]);
}
