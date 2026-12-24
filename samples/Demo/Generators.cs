// Enumerable.Range and Repeat as the start of a chain: one scenario per state the reference builds over them.
static class Generators
{
    public static Scenario[] All() =>
    [
        new("range-count", Gate.Zero, () => Enumerable.Range(3, 10).Count()),
        new("range-sum", Gate.Zero, () => Enumerable.Range(3, 10).Sum()),
        new("range-select-count", Gate.Zero, () => Enumerable.Range(3, 10).Select(x => x * 2).Count()),
        new("range-select-sum", Gate.Zero, () => Enumerable.Range(3, 10).Select(x => x * 2).Sum()),
        new("range-select-tolist", Gate.NoMore, Items: () => Enumerable.Range(3, 10).Select(x => x * 2).ToList()),
        new("range-where-count", Gate.Zero, () => Enumerable.Range(3, 10).Where(x => x > 5).Count()),
        new("range-where-select-sum", Gate.Zero, () => Enumerable.Range(3, 10).Where(x => x > 5)
            .Select(x => x * 2).Sum()),
        new("range-select-where-tolist", Gate.NoMore, Items: () => Enumerable.Range(3, 10).Select(x => x * 2)
            .Where(x => x > 10).ToList()),
        new("range-empty-where-count", Gate.Zero, () => Enumerable.Range(3, 0).Where(x => x > 5).Count()),
        new("repeat-count", Gate.Zero, () => Enumerable.Repeat(7, 5).Count()),
        new("repeat-sum", Gate.Zero, () => Enumerable.Repeat(7, 5).Sum()),
        new("repeat-tolist", Gate.NoMore, Items: () => Enumerable.Repeat(7, 5).ToList()),
        new("repeat-text-select-sum", Gate.Zero, () => Enumerable.Repeat("four", 5).Select(x => x.Length).Sum()),
        new("repeat-select-tolist", Gate.NoMore, Items: () => Enumerable.Repeat(7, 5).Select(x => x + 1).ToList()),
        new("repeat-where-count", Gate.Zero, () => Enumerable.Repeat(7, 5).Where(x => x > 5).Count()),
    ];
}
