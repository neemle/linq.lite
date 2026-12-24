using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class RequiredBranches
{
    public static IReadOnlySet<string> All(OracleSet set)
    {
        var branches = new HashSet<string>();
        foreach (var root in RootTraits.Collections)
        {
            var start = UnitTable.Start(root);
            var paths = StatePaths.From(start);
            foreach (var op in Enum.GetValues<OperatorKind>().Where(op => start.Next(op) is not null))
            {
                branches.Add(Branches.NullSource(root, op));
            }

            if (start.Next(OperatorKind.Concat) is not null)
            {
                AddOperands(branches, root);
            }

            foreach (var state in StatePaths.Rows(root))
            {
                AddArguments(branches, root, state, state == start);
                AddTerminals(branches, start, state, paths[state]);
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

    private static void AddOperands(HashSet<string> branches, RootKind root)
    {
        foreach (var operand in RootTraits.Collections)
        {
            branches.Add(Branches.Operand(root, operand, Branches.EmptyFirst));
            branches.Add(Branches.Operand(root, operand, Branches.EmptySecond));
            branches.Add(Branches.Operand(root, operand, Branches.NullSecond));
        }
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

        if (RootTraits.Generated(shape.Root))
        {
            branches.Add(Branches.RootThrows(family, shape));
        }

        // The null entries null the last link that filters and the last one that maps.
        int[] nulled =
        [
            ChainText.LastAt(shape.Operators, OperatorTraits.Filters),
            ChainText.LastAt(shape.Operators, OperatorTraits.Maps),
        ];
        foreach (var link in nulled.Where(link => link >= 0))
        {
            branches.Add(Branches.NullAt(shape.Root, shape.Operators[link], link));
        }

        foreach (var argument in Branches.Checked(shape.Terminal))
        {
            branches.Add(Branches.NullTerminal(shape.Root, shape.Terminal, shape.Operators.Count, argument));
        }
    }

    private static void AddArguments(HashSet<string> branches, RootKind root, UnitState state, bool first)
    {
        var delegates = Enum.GetValues<OperatorKind>().Where(op => !ArgumentSlots.Holds(op));
        foreach (var op in delegates.Where(op => state.Next(op) is not null))
        {
            branches.Add(Branches.Argument(root, op, first));
        }
    }

    private static void AddTerminals(
        HashSet<string> branches,
        UnitState start,
        UnitState state,
        IReadOnlyList<OperatorKind> path)
    {
        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            if (state.Answer(terminal) is not { } emission)
            {
                continue;
            }

            branches.UnionWith(
                Branches.Sources.Select(source => Branches.Terminal(state, terminal, emission, path, source)));
            branches.UnionWith(
                CountOutcomes.Possible(start, path).Select(collapsed => Branches.Outcome(state, terminal, collapsed)));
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
