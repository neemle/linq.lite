using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class StatePaths
{
    public const int SourceDepth = 3;

    private static readonly HashSet<UnitKind> WrappedSources =
    [
        UnitKind.ArrayRoot, UnitKind.ListRoot, UnitKind.IListSkipTake, UnitKind.ArraySelect, UnitKind.ListSelect,
        UnitKind.ArrayWhere, UnitKind.ListWhere, UnitKind.AppendPrepend1, UnitKind.Concat2,
    ];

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

    // One state per rule row (LINQ-244 D5), flat first and unwrapped where it can be; a wrapper over one source per class.
    public static IReadOnlyList<UnitState> Rows(RootKind root) =>
    [
        .. From(UnitTable.Start(root)).Keys
            .GroupBy(state => state.Row)
            .Select(row => row.OrderBy(state => state.HasWrapper).First())
            .Where(IsTabled)
            .OrderBy(state => state.Kind),
    ];

    private static bool IsTabled(UnitState state) =>
        !WrapperShapes.Builds(state.Kind) || WrappedSources.Contains(state.Source!.Kind);

    private static int Depth(UnitState state) => state.Source is null ? 0 : 1 + Depth(state.Source);
}
