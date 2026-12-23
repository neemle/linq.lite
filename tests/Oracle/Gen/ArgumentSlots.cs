using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ArgumentSlots
{
    private static readonly Dictionary<OperatorKind, int> Counted = new()
    {
        { OperatorKind.Skip, 0 },
        { OperatorKind.Take, int.MaxValue },
    };

    public static bool Holds(OperatorKind op) => Counted.ContainsKey(op);

    public static IReadOnlyList<ArgumentSlot> Of(Shape shape) =>
    [
        .. shape.Operators
            .Select((op, link) => (op, link))
            .Where(pair => Holds(pair.op))
            .Select(pair => new ArgumentSlot(pair.link, SlotKind.Count, Counted[pair.op])),
    ];

    public static IReadOnlyList<int> Counts(CorpusEntry entry)
    {
        var length = entry.Values?.Count ?? 0;
        return [.. new[] { -1, 0, 1, length - 1, length, length + 1, int.MaxValue }.Distinct()];
    }

    public static IReadOnlyList<IReadOnlyList<int>> Tuples(Shape shape, CorpusEntry entry)
    {
        var slots = Of(shape);
        var values = Counts(entry);
        return entry.IsValueEntry ? Product(slots.Count, values) : InTurn(slots, values);
    }

    public static string Argument(ArgumentSlot slot, int index) => slot.Kind switch
    {
        SlotKind.Count => "counts[" + index.ToString(CultureInfo.InvariantCulture) + "]",
        _ => throw new NotSupportedException("No argument text for slot " + slot.Kind),
    };

    public static string Literal(IEnumerable<IReadOnlyList<int>> tuples) =>
        "new int[][] { " + string.Join(", ", tuples.Select(Items)) + " }";

    private static string Items(IReadOnlyList<int> tuple) =>
        "new int[] { " + string.Join(", ", tuple.Select(value => value.ToString(CultureInfo.InvariantCulture))) + " }";

    private static IReadOnlyList<IReadOnlyList<int>> Product(int slots, IReadOnlyList<int> values)
    {
        IEnumerable<IReadOnlyList<int>> tuples = [[]];
        for (var slot = 0; slot < slots; slot++)
        {
            tuples = tuples.SelectMany(tuple => values.Select(value => (IReadOnlyList<int>)[.. tuple, value])).ToList();
        }

        return [.. tuples];
    }

    private static IReadOnlyList<IReadOnlyList<int>> InTurn(
        IReadOnlyList<ArgumentSlot> slots,
        IReadOnlyList<int> values) =>
    [
        .. slots
            .SelectMany((_, turn) => values.Select(value => Turned(slots, turn, value)))
            .DistinctBy(Items),
    ];

    private static IReadOnlyList<int> Turned(IReadOnlyList<ArgumentSlot> slots, int turn, int value) =>
        [.. slots.Select((slot, index) => index == turn ? value : slot.Neutral)];
}
