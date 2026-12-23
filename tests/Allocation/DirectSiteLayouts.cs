using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One chain (W is Where, S is Select) for every state of the unit table a chain reaches from a root, and the first
// and the last of them again as chains long enough to be held in more than one carrier.
internal static class DirectSiteLayouts
{
    private const int Long = 4;

    public static List<string> Of(RootKind root)
    {
        var paths = new List<string>();
        var seen = new HashSet<UnitState> { UnitTable.Start(root) };
        var queue = new Queue<(UnitState State, string Path)>([(UnitTable.Start(root), string.Empty)]);
        while (queue.TryDequeue(out var at))
        {
            foreach (var op in Enum.GetValues<OperatorKind>())
            {
                if (at.State.Next(op) is { } next && seen.Add(next))
                {
                    paths.Add(at.Path + Letter(op));
                    queue.Enqueue((next, paths[^1]));
                }
            }
        }

        return [.. paths, Stretched(paths[0]), Stretched(paths[^1])];
    }

    public static bool IsLong(string layout) => layout.Length == Long;

    private static string Stretched(string path) => new string(path[0], Long - path.Length) + path;

    private static char Letter(OperatorKind op) => op switch
    {
        OperatorKind.Where => 'W',
        OperatorKind.Select => 'S',
        _ => throw new NotSupportedException("No rows for " + op + "."),
    };
}
