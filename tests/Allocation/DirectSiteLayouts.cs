using LinqLite.Emit;

namespace LinqLite.Integration.Tests;

// One chain (W Where, S Select, K Skip) per state of the unit table those links reach with a flagged kind, short and
// long. The throws of Append, Prepend and Concat are WrapperAllocationTests'.
internal static class DirectSiteLayouts
{
    private const int Long = 4;

    // Behind a Select at a generic site: one stage, a Where before it, and several levels.
    public static readonly string[] BehindSelect = ["S", "WS", "SWSW"];

    private static readonly OperatorKind[] Written = [OperatorKind.Where, OperatorKind.Select, OperatorKind.Skip];

    public static List<string> Of(RootKind root)
    {
        var paths = new List<string>();
        var seen = new HashSet<UnitKind> { UnitTable.Start(root).Kind };
        var queue = new Queue<(UnitState State, string Path)>([(UnitTable.Start(root), string.Empty)]);
        while (queue.TryDequeue(out var at))
        {
            foreach (var op in Written)
            {
                if (at.State.Next(op) is { } next && Answers(next) && seen.Add(next.Kind))
                {
                    paths.Add(at.Path + Letter(op));
                    queue.Enqueue((next, paths[^1]));
                }
            }
        }

        var lambdas = paths.Where(path => !path.Contains('K')).ToList();
        return [.. paths, Stretched(lambdas[0]), Stretched(lambdas[^1])];
    }

    public static bool IsLong(string layout) => layout.Length >= Long;

    private static bool Answers(UnitState state) =>
        Enum.GetValues<TerminalKind>().Where(TerminalForms.OwnFrame).Any(kind => state.Answer(kind) is not null);

    private static string Stretched(string path) => new string(path[0], Long - path.Length) + path;

    private static char Letter(OperatorKind op) => op switch
    {
        OperatorKind.Where => 'W',
        OperatorKind.Select => 'S',
        OperatorKind.Skip => 'K',
        _ => throw new NotSupportedException("No rows for " + op + "."),
    };
}
