using LinqLite.Emit;

namespace LinqLite.Oracle;

// The two arguments of a root call: the source of a row is an array of them, and the program calls the root with it.
internal static class RootCorpus
{
    private static readonly IReadOnlyList<CorpusEntry> Ranges =
    [
        Range("r0", 0, 0, Situation.Empty),
        Range("r1", 5, 1, Situation.One),
        Range("r5", -2, 5, Situation.Many),
        Range("rLow", int.MinValue, 3, Situation.Many),
        Range("rEnd", int.MaxValue - 2, 3, Situation.OverflowTail),
        Rejected("rNegative", 0, -1),
        Rejected("rPast", int.MaxValue, 2),
        .. Armed(5, 4, (name, arming, situation) => Range(name, 3, 5, situation, arming)),
    ];

    private static readonly IReadOnlyList<CorpusEntry> Repeats =
    [
        Repeat("r0", 7, 0, Situation.Empty),
        Repeat("r1", 7, 1, Situation.One),
        Repeat("r4", 7, 4, Situation.Many),
        Repeat("rNull", 0, 3, Situation.Many),
        Repeat("rEnd", int.MaxValue, 4, Situation.OverflowTail),
        Rejected("rNegative", 7, -1),
        .. Armed(3, 3, (name, arming, situation) => Repeat(name, 3, 5, situation, arming)),
    ];

    public static string Call(RootKind root, Domain domain, string source) => root switch
    {
        RootKind.Range => "Enumerable.Range(" + source + "[0], " + source + "[1])",
        RootKind.Repeat => "Enumerable.Repeat(" + domain.Make(source + "[0]") + ", " + source + "[1])",
        _ => throw new NotSupportedException("No root call for " + root),
    };

    public static IReadOnlyList<CorpusEntry> Of(Shape shape) => shape.Root switch
    {
        RootKind.Range => Ranges,
        RootKind.Repeat => Repeats,
        _ => throw new NotSupportedException("No root corpus for " + shape.Root),
    };

    private static CorpusEntry Range(
        string name,
        int first,
        int count,
        Situation situation,
        string arming = "") => new(
        name,
        [.. Enumerable.Range(0, count).Select(at => unchecked(first + at))],
        arming,
        situation,
        (first, count));

    private static CorpusEntry Repeat(
        string name,
        int element,
        int count,
        Situation situation,
        string arming = "") => new(
        name,
        [.. Enumerable.Repeat(element, count)],
        arming,
        situation,
        (element, count));

    private static CorpusEntry Rejected(string name, int first, int count) =>
        new(name, [], string.Empty, Situation.RootThrows, (first, count));

    private static IEnumerable<CorpusEntry> Armed(
        int predicate,
        int selector,
        Func<string, string, Situation, CorpusEntry> made) =>
    [
        made("throwPredicate", "predicateThrowsOn: " + predicate, Situation.PredicateThrows),
        made("throwSelector", "selectorThrowsOn: " + selector, Situation.SelectorThrows),
        made("nullPredicate", string.Empty, Situation.NullPredicate),
        made("nullSelector", string.Empty, Situation.NullSelector),
        made("nullTerminal", string.Empty, Situation.NullTerminal),
        made("nullResult", string.Empty, Situation.NullResult),
        made("throwTerminal", "terminalThrowsAt: 2", Situation.TerminalThrows),
        made("decideThird", "terminalDecidesAt: 3, whereAccepts: true", Situation.TerminalDecides),
    ];
}
