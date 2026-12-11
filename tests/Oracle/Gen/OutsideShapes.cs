using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class OutsideShapes
{
    private const OperatorKind Where = OperatorKind.Where;

    private const OperatorKind Select = OperatorKind.Select;

    private static readonly OperatorKind[][] BeforeDistinct = [[], [Where], [Select], [Where, Select]];

    private static readonly OperatorKind[][] BeforeToArray = [[Where], [Select], [Where, Select], [Select, Select]];

    private static readonly (OperatorKind[] Tail, TerminalKind Terminal)[] Tails =
    [
        ([], TerminalKind.Count),
        ([], TerminalKind.ToList),
        ([Select], TerminalKind.Sum),
    ];

    public static List<Shape> Distinct() =>
    [
        .. Enum.GetValues<RootKind>().SelectMany(root => BeforeDistinct
            .SelectMany(before => Tails.Select(tail => Cut(root, before, tail)))
            .Concat(Typed(root))),
    ];

    public static List<Shape> ToArray() =>
    [
        .. Enum.GetValues<RootKind>().SelectMany(root => BeforeToArray.Select(before => new Shape(
            root,
            before,
            TerminalKind.ToList,
            Outside: new Outside(OutsideLink.ToArray, before.Length)))),
    ];

    private static Shape Cut(RootKind root, OperatorKind[] before, (OperatorKind[] Tail, TerminalKind Terminal) tail) =>
        new(root, [.. before, .. tail.Tail], tail.Terminal, Outside: new Outside(OutsideLink.Distinct, before.Length));

    private static IEnumerable<Shape> Typed(RootKind root) =>
        new[] { TerminalKind.Count, TerminalKind.ToList }.Select(terminal => new Shape(
            root,
            [Select],
            terminal,
            [Domain.Int, Domain.Text],
            Outside: new Outside(OutsideLink.Distinct, 1)));
}
