using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class RequiredBranches
{
    public static IReadOnlySet<string> All(OracleSet set)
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

        foreach (var selection in set.Families)
        {
            foreach (var shape in selection.Shapes)
            {
                AddShape(branches, selection.Family, shape);
            }
        }

        return branches;
    }

    private static void AddShape(HashSet<string> branches, ChainFamily family, Shape shape)
    {
        foreach (var site in shape.Sites.Where(site => !site.Accepted))
        {
            branches.Add(Branches.Refused(site));
        }

        if (!shape.Accepted)
        {
            return;
        }

        branches.UnionWith(Branches.Sources.Select(source => Branches.Intercepted(family, shape, source)));
        if (shape.Terminal == TerminalKind.Sum && FamilySelection.RunsOverflow(family))
        {
            branches.Add(Branches.OverflowTail(family, shape));
        }

        foreach (var op in shape.Operators.Distinct())
        {
            branches.Add(Branches.NullAt(shape.Root, op, shape.Operators.ToList().LastIndexOf(op)));
        }

        foreach (var argument in Branches.Checked(shape.Terminal))
        {
            branches.Add(Branches.NullTerminal(shape.Root, shape.Terminal, shape.Operators.Count, argument));
        }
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
            if (state.Answer(terminal) is not { } emission)
            {
                continue;
            }

            branches.UnionWith(
                Branches.Sources.Select(source => Branches.Terminal(state, terminal, emission, path, source)));
            if (terminal == TerminalKind.Sum)
            {
                branches.Add(Branches.TableOverflowTail(state));
            }

            foreach (var argument in Branches.Checked(terminal))
            {
                branches.Add(Branches.TableNullTerminal(state, terminal, argument));
            }
        }
    }
}
