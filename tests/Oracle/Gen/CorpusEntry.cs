using System.Globalization;
using LinqLite.Emit;

namespace LinqLite.Oracle;

internal sealed record CorpusEntry(
    string Name,
    IReadOnlyList<int>? Values,
    string Arming,
    Situation Situation,
    (int First, int Count)? Call = null)
{
    public Func<OperatorKind, bool>? NullLambda => Situation switch
    {
        Situation.NullPredicate => OperatorTraits.Filters,
        Situation.NullSelector => OperatorTraits.Maps,
        _ => null,
    };

    public string? NulledLink => Situation switch
    {
        Situation.NullPredicate => nameof(OperatorKind.Where),
        Situation.NullSelector => nameof(OperatorKind.Select),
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
        (RootKind.Collection, null) => "Trace.NullWalked()!",
        (RootKind.Collection, _) => "new Walked(new int[] { " + Items(Values) + " })",
        _ => throw new NotSupportedException("No corpus root for " + root),
    };

    public string Source(RootKind root, Domain domain)
    {
        if (Call is { } call)
        {
            return "new int[] { " + Items([call.First, call.Count]) + " }";
        }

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

    private static string Items(IEnumerable<int> values) =>
        string.Join(", ", values.Select(value => value.ToString(CultureInfo.InvariantCulture)));
}
