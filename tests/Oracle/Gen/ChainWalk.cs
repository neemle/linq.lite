using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainWalk
{
    public static IReadOnlyList<ChainSpec> All(OracleSet set)
    {
        var chains = new List<ChainSpec>();
        foreach (var root in CorpusRoots.All)
        {
            var paths = StatePaths.From(UnitTable.Start(root));
            foreach (var state in StatePaths.Rows(root))
            {
                foreach (var entry in set.Corpus)
                {
                    chains.AddRange(Chains(root, state, paths, entry));
                }
            }
        }

        foreach (var selection in set.Families)
        {
            foreach (var shape in selection.Shapes)
            {
                foreach (var entry in set.EntriesOf(selection, shape))
                {
                    var id = FamilyId(selection.Family, shape, entry);
                    var group = selection.Family + shape.Kind?.Name + shape.Root;
                    chains.Add(new ChainSpec(id, group, selection.Family, shape, entry));
                }
            }
        }

        return chains;
    }

    public static IReadOnlyList<Shape> TableShapes()
    {
        var shapes = new List<Shape>();
        foreach (var root in CorpusRoots.All)
        {
            var paths = StatePaths.From(UnitTable.Start(root));
            foreach (var state in StatePaths.Rows(root))
            {
                shapes.AddRange(Chains(root, state, paths, Corpus.Entries[0]).Select(chain => chain.Shape));
            }
        }

        return shapes;
    }

    private static IEnumerable<ChainSpec> Chains(
        RootKind root,
        UnitState state,
        IReadOnlyDictionary<UnitState, IReadOnlyList<OperatorKind>> paths,
        CorpusEntry entry)
    {
        foreach (var op in Enum.GetValues<OperatorKind>())
        {
            var next = state.Next(op);
            if (next is null)
            {
                continue;
            }

            foreach (var shape in new Shape(root, [.. paths[state], op], TerminalKind.ToList).Alternating())
            {
                yield return new ChainSpec(Id(state, shape, op, entry), state.Name, ChainFamily.Table, shape, entry);
            }
        }

        foreach (var terminal in TerminalForms.Tabled.Where(kind => state.Answer(kind) is not null))
        {
            foreach (var shape in new Shape(root, paths[state], terminal).Alternating())
            {
                var id = Id(state, shape, terminal, entry);
                yield return new ChainSpec(id, state.Name, ChainFamily.Table, shape, entry);
            }
        }
    }

    // A state's name does not tell the kind of an operand, so an id names it ahead of the step.
    private static string Id(UnitState state, Shape shape, Enum step, CorpusEntry entry) =>
        state.Name + "." + string.Concat((shape.Operands ?? []).Select(kind => kind + "Operand.")) + step + "."
        + entry.Name;

    private static string FamilyId(ChainFamily family, Shape shape, CorpusEntry entry)
    {
        var spelling = family == ChainFamily.Later ? "Spelled" : shape.Kind?.Name;
        return family + "." + (spelling is null ? string.Empty : spelling + ".") + shape.Root + "." + shape.IdText
            + "." + entry.Name;
    }
}
