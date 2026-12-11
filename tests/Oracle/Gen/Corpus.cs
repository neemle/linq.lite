using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record CorpusEntry(string Name, string Source, string Arming, Situation Situation)
{
    public OperatorKind? NullLambda => Situation switch
    {
        Situation.NullPredicate => OperatorKind.Where,
        Situation.NullSelector => OperatorKind.Select,
        _ => null,
    };
}

public static class Corpus
{
    private static readonly int[] Values = [3, -2, 7, 0, 5];

    internal static IReadOnlyList<CorpusEntry> Entries { get; } =
    [
        new CorpusEntry("n0", ArrayLiteral([]), string.Empty, Situation.Empty),
        new CorpusEntry("n1", ArrayLiteral(Values.Take(1)), string.Empty, Situation.One),
        new CorpusEntry("n2", ArrayLiteral(Values.Take(2)), string.Empty, Situation.Many),
        new CorpusEntry("n5", ArrayLiteral(Values), string.Empty, Situation.Many),
        new CorpusEntry("throwPredicate", ArrayLiteral(Values), "predicateThrowsOn: 7", Situation.PredicateThrows),
        new CorpusEntry("throwSelector", ArrayLiteral(Values), "selectorThrowsOn: -2", Situation.SelectorThrows),
        new CorpusEntry("overflow", ArrayLiteral([int.MaxValue, 1]), string.Empty, Situation.Overflow),
        new CorpusEntry("overflowSelect", ArrayLiteral([1073741825, 1073741825]), string.Empty, Situation.Overflow),
        new CorpusEntry("nullSource", "Trace.NullArray()!", string.Empty, Situation.NullSource),
        new CorpusEntry("nullPredicate", ArrayLiteral(Values), string.Empty, Situation.NullPredicate),
        new CorpusEntry("nullSelector", ArrayLiteral(Values), string.Empty, Situation.NullSelector),
    ];

    public static int EntryCount { get; } = Entries.Count;

    private static string ArrayLiteral(IEnumerable<int> values)
    {
        var items = values.Select(value => value.ToString(CultureInfo.InvariantCulture)).ToList();
        return items.Count == 0 ? "new int[] { }" : "new int[] { " + string.Join(", ", items) + " }";
    }
}
