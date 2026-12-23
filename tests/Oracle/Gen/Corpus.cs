using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record CorpusEntry(string Name, IReadOnlyList<int>? Values, string Arming, Situation Situation)
{
    public OperatorKind? NullLambda => Situation switch
    {
        Situation.NullPredicate => OperatorKind.Where,
        Situation.NullSelector => OperatorKind.Select,
        _ => null,
    };

    public bool NullsTerminal => Situation == Situation.NullTerminal;

    public bool NullsResult => Situation == Situation.NullResult;

    public bool IsValueEntry =>
        Values is not null && Arming.Length == 0 && NullLambda is null && !NullsTerminal && !NullsResult;

    public string Source(RootKind root) => (root, Values) switch
    {
        (RootKind.Array, null) => "Trace.NullArray()!",
        (RootKind.List, null) => "Trace.NullList()!",
        (RootKind.Array, _) => Values.Count == 0 ? "new int[] { }" : "new int[] { " + Items(Values) + " }",
        (RootKind.List, _) => Values.Count == 0 ? "new List<int>()" : "new List<int> { " + Items(Values) + " }",
        _ => throw new NotSupportedException("No corpus root for " + root),
    };

    public string Source(RootKind root, Domain domain)
    {
        if (domain == Domain.Int)
        {
            return Source(root);
        }

        var type = domain.Type;
        return (root, Values) switch
        {
            (RootKind.Array, null) => "Trace.NullArrayOf<" + type + ">()!",
            (RootKind.List, null) => "Trace.NullListOf<" + type + ">()!",
            (RootKind.Array, _) => "new " + type + "[] { " + Items(domain, Values) + " }",
            (RootKind.List, _) => "new List<" + type + "> { " + Items(domain, Values) + " }",
            _ => throw new NotSupportedException("No corpus root for " + root),
        };
    }

    private static string Items(Domain domain, IEnumerable<int> values) =>
        string.Join(", ", values.Select(value => domain.Make(value.ToString(CultureInfo.InvariantCulture))));

    private static string Items(IEnumerable<int> values) => string.Join(", ", values.Select(value => value.ToString(CultureInfo.InvariantCulture)));
}

public static class Corpus
{
    private static readonly int[] Values = [3, -2, 7, 0, 5];

    internal static IReadOnlyList<CorpusEntry> Entries { get; } =
    [
        new CorpusEntry("n0", [], string.Empty, Situation.Empty),
        new CorpusEntry("n1", [.. Values.Take(1)], string.Empty, Situation.One),
        new CorpusEntry("n2", [.. Values.Take(2)], string.Empty, Situation.Many),
        new CorpusEntry("n5", Values, string.Empty, Situation.Many),
        new CorpusEntry("throwPredicate", Values, "predicateThrowsOn: 7", Situation.PredicateThrows),
        new CorpusEntry("throwSelector", Values, "selectorThrowsOn: -2", Situation.SelectorThrows),
        new CorpusEntry("overflow", [int.MaxValue, 1], string.Empty, Situation.Overflow),
        new CorpusEntry("overflowSelect", [1073741825, 1073741825], string.Empty, Situation.Overflow),
        new CorpusEntry("overflowTail", [int.MaxValue, 1, 2, 3], string.Empty, Situation.OverflowTail),
        new CorpusEntry("overflowSelectTail", [1073741825, 1073741825, 3, 5], string.Empty, Situation.OverflowTail),
        new CorpusEntry("nullSource", null, string.Empty, Situation.NullSource),
        new CorpusEntry("nullPredicate", Values, string.Empty, Situation.NullPredicate),
        new CorpusEntry("nullSelector", Values, string.Empty, Situation.NullSelector),
        new CorpusEntry("nullTerminal", Values, string.Empty, Situation.NullTerminal),
        new CorpusEntry("throwTerminal", Values, "terminalThrowsAt: 1", Situation.TerminalThrows),
        new CorpusEntry("throwTerminalLater", Values, "terminalThrowsAt: 2", Situation.TerminalThrows),
        new CorpusEntry("nullResult", Values, string.Empty, Situation.NullResult),
        new CorpusEntry("throwResult", [], "terminalThrowsAt: 1", Situation.TerminalThrows),
        new CorpusEntry("decideFirst", Values, "terminalDecidesAt: 1, whereAccepts: true", Situation.TerminalDecides),
        new CorpusEntry("decideThird", Values, "terminalDecidesAt: 3, whereAccepts: true", Situation.TerminalDecides),
        new CorpusEntry("decideNever", Values, "terminalDecidesAt: 0, whereAccepts: true", Situation.TerminalDecides),
        new CorpusEntry("throwPredicateBack", [3, 7, 0], "predicateThrowsOn: 7", Situation.PredicateThrows),
        new CorpusEntry("throwSelectorLast", [3, -2, 7], "selectorThrowsOn: 7", Situation.SelectorThrows),
        new CorpusEntry("noPass", [-2, 0, 4], string.Empty, Situation.NoMatch),
        new CorpusEntry("repeated", [3, 5, 3, 5, 3], string.Empty, Situation.NoMatch),
        new CorpusEntry("extremes", [int.MinValue, 3, int.MaxValue, -1073741824, 5], string.Empty, Situation.NoMatch),
    ];

    public static int EntryCount { get; } = Entries.Count;
}
