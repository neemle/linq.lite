using System.Globalization;

namespace LinqLite.Oracle;

internal sealed record CorpusEntry(string Name, string Source, string Arming);

public static class Corpus
{
    private static readonly int[] Values = [3, -2, 7, 0, 5];

    internal static IReadOnlyList<CorpusEntry> Entries { get; } =
    [
        .. new[] { 0, 1, 2, Values.Length }.Select(length => new CorpusEntry("n" + length, ArrayLiteral(Values.Take(length)), string.Empty)),
        new CorpusEntry("throwPredicate", ArrayLiteral(Values), "predicateThrowsOn: 7"),
        new CorpusEntry("throwSelector", ArrayLiteral(Values), "selectorThrowsOn: -2"),
        new CorpusEntry("overflow", ArrayLiteral([int.MaxValue, 1]), string.Empty),
        new CorpusEntry("nullSource", "Trace.NullArray()!", string.Empty),
    ];

    public static int EntryCount { get; } = Entries.Count;

    private static string ArrayLiteral(IEnumerable<int> values)
    {
        var items = values.Select(value => value.ToString(CultureInfo.InvariantCulture)).ToList();
        return items.Count == 0 ? "new int[] { }" : "new int[] { " + string.Join(", ", items) + " }";
    }
}
