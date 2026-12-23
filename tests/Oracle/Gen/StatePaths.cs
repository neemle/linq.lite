using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class StatePaths
{
    public const int SourceDepth = 3;

    public static IReadOnlyDictionary<UnitState, IReadOnlyList<OperatorKind>> From(UnitState start)
    {
        var paths = new Dictionary<UnitState, IReadOnlyList<OperatorKind>> { [start] = [] };
        var queue = new Queue<UnitState>([start]);
        while (queue.Count > 0)
        {
            var state = queue.Dequeue();
            foreach (var op in Enum.GetValues<OperatorKind>())
            {
                var next = state.Next(op);
                if (next is not null && Depth(next) <= SourceDepth && paths.TryAdd(next, [.. paths[state], op]))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return paths;
    }

    // One state per rule row, a row being a kind over a class of source (Decision on LINQ-244, D5): the flat states
    // in the order of the table, then the structural ones.
    public static IReadOnlyList<UnitState> Rows(RootKind root) =>
    [
        .. From(UnitTable.Start(root)).Keys
            .GroupBy(state => (state.Kind, state.Source?.Kind))
            .Select(row => row.First())
            .OrderBy(state => state.Kind),
    ];

    private static int Depth(UnitState state) => state.Source is null ? 0 : 1 + Depth(state.Source);
}
