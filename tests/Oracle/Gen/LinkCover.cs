using LinqLite.Emit;

namespace LinqLite.Oracle;

// Every sequence of links is written; a terminal follows every two adjacent links of three, and every three of more.
internal static class LinkCover
{
    private const int Longest = 3;

    private static readonly List<(OperatorKind Op, RootKind? Operand)> Short = Letters(Longest);

    private static readonly List<(OperatorKind Op, RootKind? Operand)> Long = Letters(Longest + 1);

    private static readonly IReadOnlyList<TerminalKind> Terminals = Enum.GetValues<TerminalKind>();

    public static IReadOnlyList<OperatorKind> Operators(int length) =>
    [
        .. Enum.GetValues<OperatorKind>()
            .Where(op => UnitTable.States.Any(state => state.Next(op) is not null))
            .Where(op => length <= Longest || !ArgumentSlots.Holds(op)),
    ];

    public static bool Writes(Shape shape) => TakesEveryTerminal(shape) || InTurn(shape) || CountsWhatItAdds(shape);

    private static bool TakesEveryTerminal(Shape shape) =>
        shape.Operators.Contains(OperatorKind.TakeRange)
        || !shape.Operators.Any(op => OperatorTraits.Indexed(op) || WrapperShapes.Adds(op));

    private static bool CountsWhatItAdds(Shape shape) =>
        shape.Terminal == TerminalKind.Count && shape.Operators.Any(WrapperShapes.Adds);

    private static bool InTurn(Shape shape)
    {
        var length = shape.Operators.Count;
        var letters = length <= Longest ? Short : Long;
        var open = length - Math.Min(length - 1, Longest);
        var block = (int)Math.Pow(letters.Count, open);
        var sum = Enumerable.Range(0, length)
            .Sum(at => At(letters, shape, at) * (open > 1 && at % Longest == 1 ? letters.Count : 1));
        var turns = (Terminals.Count + block - 1) / block;
        return Enumerable.Range(0, turns)
            .Any(turn => Terminals[(sum + (turn * block)) % Terminals.Count] == shape.Terminal);
    }

    private static int At(List<(OperatorKind Op, RootKind? Operand)> letters, Shape shape, int link)
    {
        var op = shape.Operators[link];
        RootKind? operand = op == OperatorKind.Concat ? shape.OperandAt(link) : null;
        return letters.IndexOf((op, operand));
    }

    private static List<(OperatorKind Op, RootKind? Operand)> Letters(int length) =>
    [
        .. Operators(length).SelectMany(op => op == OperatorKind.Concat
            ? Enum.GetValues<RootKind>().Select(kind => (op, (RootKind?)kind))
            : [(op, null)]),
    ];
}
