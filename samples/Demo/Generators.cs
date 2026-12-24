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
        new("range-any", Gate.Zero, () => Enumerable.Range(3, 10).Any() ? 1 : 0),
        new("range-first", Gate.Zero, () => Enumerable.Range(3, 10).First()),
        new("range-last", Gate.Zero, () => Enumerable.Range(3, 10).Last()),
        new("range-lastp", Gate.Zero, () => Enumerable.Range(3, 10).Last(x => x < 9)),
        new("range-one-single", Gate.Zero, () => Enumerable.Range(3, 1).Single()),
        new("range-elementat", Gate.Zero, () => Enumerable.Range(3, 10).ElementAt(4)),
        new("range-contains", Gate.Zero, () => Enumerable.Range(3, 10).Contains(12) ? 1 : 0),
        new("range-select-last", Gate.Zero, () => Enumerable.Range(3, 10).Select(x => x * 2).Last()),
        new("range-select-contains", Gate.Zero, () => Enumerable.Range(3, 10).Select(x => x * 2).Contains(8) ? 1 : 0),
        new("repeat-contains", Gate.Zero, () => Enumerable.Repeat(7, 5).Contains(7) ? 1 : 0),
        new("repeat-select-elementat", Gate.Zero, () => Enumerable.Repeat(7, 5).Select(x => x + 1).ElementAt(2)),
        new("repeat-count", Gate.Zero, () => Enumerable.Repeat(7, 5).Count()),
        new("repeat-sum", Gate.Zero, () => Enumerable.Repeat(7, 5).Sum()),
        new("repeat-tolist", Gate.NoMore, Items: () => Enumerable.Repeat(7, 5).ToList()),
        new("repeat-text-select-sum", Gate.Zero, () => Enumerable.Repeat("four", 5).Select(x => x.Length).Sum()),
        new("repeat-select-tolist", Gate.NoMore, Items: () => Enumerable.Repeat(7, 5).Select(x => x + 1).ToList()),
        new("repeat-where-count", Gate.Zero, () => Enumerable.Repeat(7, 5).Where(x => x > 5).Count()),
    ];
}
