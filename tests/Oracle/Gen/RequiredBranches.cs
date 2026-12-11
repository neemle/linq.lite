using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class RequiredBranches
{
    public static IReadOnlySet<string> All()
    {
        var branches = new HashSet<string>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            var start = UnitTable.Start(root);
            var paths = StatePaths.From(start);
            foreach (var op in Enum.GetValues<OperatorKind>().Where(op => start.Next(op) is not null))
            {
                branches.Add(Branches.NullSource(root, op));
            }

            foreach (var state in UnitTable.States.Where(paths.ContainsKey))
            {
                AddArguments(branches, root, state, state == start);
                AddTerminals(branches, state, paths[state]);
            }
        }

        return branches;
    }

    private static void AddArguments(HashSet<string> branches, RootKind root, UnitState state, bool first)
    {
        foreach (var op in Enum.GetValues<OperatorKind>().Where(op => state.Next(op) is not null))
        {
            branches.Add(Branches.Argument(root, op, first));
        }
    }

    private static void AddTerminals(HashSet<string> branches, UnitState state, IReadOnlyList<OperatorKind> path)
    {
        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            if (state.Answer(terminal) is { } emission)
            {
                branches.UnionWith(Branches.Sources.Select(source => Branches.Terminal(state, terminal, emission, path, source)));
            }
        }
    }
}
