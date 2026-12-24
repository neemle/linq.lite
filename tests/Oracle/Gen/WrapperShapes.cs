using LinqLite.Emit;

namespace LinqLite.Oracle;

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

    private static readonly TerminalKind[] TypedTerminals = [TerminalKind.ToList, TerminalKind.Contains];

    public static bool Adds(OperatorKind op) => Wrappers.Any(wrapper => wrapper.Op == op);

    public static List<Shape> Refused() =>
    [
        .. Alone().Concat(Placed()).Concat(Paired()).Concat(Typed()).Where(shape => !shape.Fold.Accepted),
    ];

    private static IEnumerable<Shape> Alone() =>
        from root in Enum.GetValues<RootKind>()
        from wrapper in Wrappers
        from terminal in Enum.GetValues<TerminalKind>()
        select Of(root, terminal, wrapper);

    private static IEnumerable<Shape> Placed() =>
        from root in Enum.GetValues<RootKind>()
        from wrapper in Wrappers
        from first in Plain
        from second in Plain
        from links in new WrapperLink[][]
        {
            [wrapper, first, second],
            [first, wrapper, second],
            [first, second, wrapper],
        }
        select Of(root, TerminalKind.ToList, links);

    private static IEnumerable<Shape> Paired() =>
        from root in Enum.GetValues<RootKind>()
        from first in Wrappers
        from second in Wrappers
        select Of(root, TerminalKind.ToList, first, second);

    private static IEnumerable<Shape> Typed() =>
        from domain in Domain.Others
        from root in Enum.GetValues<RootKind>()
        from wrapper in Wrappers
        from terminal in TypedTerminals
        select Of(root, terminal, wrapper) with { Path = [domain, domain] };

    private static Shape Of(RootKind root, TerminalKind terminal, params WrapperLink[] links) => new(
        root,
        [.. links.Select(link => link.Op)],
        terminal,
        Operands: [.. links.Where(link => link.Operand is not null).Select(link => link.Operand!.Value)]);
}
