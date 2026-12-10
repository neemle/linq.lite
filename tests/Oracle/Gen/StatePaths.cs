using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class StatePaths
{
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
                if (next is not null && paths.TryAdd(next, [.. paths[state], op]))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return paths;
    }
}
