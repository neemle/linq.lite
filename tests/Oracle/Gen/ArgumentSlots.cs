using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ArgumentSlots
{
    private static readonly Dictionary<OperatorKind, (SlotKind Kind, int Neutral)> Slotted = new()
    {
        { OperatorKind.Skip, (SlotKind.Count, 0) },
        { OperatorKind.Take, (SlotKind.Count, int.MaxValue) },
        { OperatorKind.Append, (SlotKind.Item, SlotValues.AbsentItem) },
        { OperatorKind.Prepend, (SlotKind.Item, SlotValues.AbsentItem) },
        { OperatorKind.Concat, (SlotKind.Sequence, SlotValues.SeveralOperand) },
        { OperatorKind.TakeRange, (SlotKind.Range, SlotValues.WholeRange) },
    };

    public static bool Holds(OperatorKind op) => Slotted.ContainsKey(op);

    public static bool Counts(OperatorKind op) =>
        Slotted.TryGetValue(op, out var slot) && slot.Kind is SlotKind.Count or SlotKind.Range;

    public static IReadOnlyList<ArgumentSlot> Of(Shape shape) =>
    [
        .. shape.Operators
            .Select((op, link) => (op, link))
            .Where(pair => Holds(pair.op))
            .Select(pair => new ArgumentSlot(pair.link, Slotted[pair.op].Kind, Slotted[pair.op].Neutral)),
    ];

    public static IReadOnlyList<int> Counts(CorpusEntry entry)
    {
        var length = entry.Values?.Count ?? 0;
        return [.. new[] { -1, 0, 1, length - 1, length, length + 1, int.MaxValue }.Distinct()];
    }

    public static IReadOnlyList<IReadOnlyList<int>> Tuples(Shape shape, CorpusEntry entry)
    {
        var slots = Of(shape);
        var values = slots.Select(slot => Values(shape, slot, entry)).ToList();
        return Crosses(slots, entry) ? Product(values) : InTurn(slots, values);
    }

    public static string Argument(Shape shape, ArgumentSlot slot, int index)
    {
        var value = "counts[" + index.ToString(CultureInfo.InvariantCulture) + "]";
        return slot.Kind switch
        {
            SlotKind.Count => value,
            SlotKind.Item => SlotValues.Item(shape, slot.Link, value),
            SlotKind.Sequence => SlotValues.Operand(shape, slot.Link, value),
            SlotKind.Range => "Trace.Cut(" + value + ")",
            _ => throw new NotSupportedException("No argument text for slot " + slot.Kind),
        };
    }

    public static string Source(Shape shape, CorpusEntry entry)
    {
        var slots = Of(shape);
        return slots.Count > 1 && Crosses(slots, entry)
            ? "Trace.Product(" + string.Join(", ", slots.Select(slot => Items(Values(shape, slot, entry)))) + ")"
            : "new int[][] { " + string.Join(", ", Tuples(shape, entry).Select(Items)) + " }";
    }

    // Counts act on each other; an item or an operand only takes its place, so past two slots each is swept alone.
    private static bool Crosses(IReadOnlyList<ArgumentSlot> slots, CorpusEntry entry) => entry.IsValueEntry
        && (slots.Count <= 2 || slots.All(slot => slot.Kind == SlotKind.Count));

    private static IReadOnlyList<int> Values(Shape shape, ArgumentSlot slot, CorpusEntry entry) => slot.Kind switch
    {
        SlotKind.Count => Counts(entry),
        SlotKind.Item => SlotValues.Items,
        SlotKind.Sequence => SlotValues.Operands(shape.Root, shape.OperandAt(slot.Link)),
        SlotKind.Range => SlotValues.Ranges(entry.Values?.Count ?? 0),
        _ => throw new NotSupportedException("No values for slot " + slot.Kind),
    };

    private static string Items(IReadOnlyList<int> tuple) =>
        "new int[] { " + string.Join(", ", tuple.Select(value => value.ToString(CultureInfo.InvariantCulture))) + " }";

    private static IReadOnlyList<IReadOnlyList<int>> Product(IReadOnlyList<IReadOnlyList<int>> slots)
    {
        IEnumerable<IReadOnlyList<int>> tuples = [[]];
        foreach (var values in slots)
        {
            tuples = tuples
                .SelectMany(tuple => values.Select<int, IReadOnlyList<int>>(value => [.. tuple, value]))
                .ToList();
        }

        return [.. tuples];
    }

    private static IReadOnlyList<IReadOnlyList<int>> InTurn(
        IReadOnlyList<ArgumentSlot> slots,
        IReadOnlyList<IReadOnlyList<int>> values) =>
    [
        .. slots
            .SelectMany((_, turn) => values[turn].Select(value => Turned(slots, turn, value)))
            .DistinctBy(Items),
    ];

    private static IReadOnlyList<int> Turned(IReadOnlyList<ArgumentSlot> slots, int turn, int value) =>
        [.. slots.Select((slot, index) => index == turn ? value : slot.Neutral)];
}
