using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainWalk
{
    public static IReadOnlyList<ChainSpec> All(OracleSet set)
    {
        var chains = new List<ChainSpec>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            var paths = StatePaths.From(UnitTable.Start(root));
            foreach (var state in UnitTable.States.Where(paths.ContainsKey))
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
                foreach (var entry in set.Corpus.Where(selection.Applies))
                {
                    var id = FamilyId(selection.Family, shape, entry);
                    var group = selection.Family + shape.Root.ToString();
                    chains.Add(new ChainSpec(id, group, selection.Family, shape, entry));
                }
            }
        }

        return chains;
    }

    public static IReadOnlyList<Shape> TableShapes()
    {
        var shapes = new List<Shape>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            var paths = StatePaths.From(UnitTable.Start(root));
            foreach (var state in UnitTable.States.Where(paths.ContainsKey))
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
            if (next is not null)
            {
                var shape = new Shape(root, [.. paths[state], op], LastAnswer(next));
                yield return new ChainSpec(Id(state, op, entry), state.Name, ChainFamily.Table, shape, entry);
            }
        }

        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            if (state.Answer(terminal) is not null)
            {
                var shape = new Shape(root, paths[state], terminal);
                yield return new ChainSpec(Id(state, terminal, entry), state.Name, ChainFamily.Table, shape, entry);
            }
        }
    }

    private static TerminalKind LastAnswer(UnitState state) =>
        Enum.GetValues<TerminalKind>().Last(terminal => state.Answer(terminal) is not null);

    private static string Id(UnitState state, Enum step, CorpusEntry entry) => state.Name + "." + step + "." + entry.Name;

    private static string FamilyId(ChainFamily family, Shape shape, CorpusEntry entry) =>
        family + "." + shape.Root + "." + shape.IdText + "." + entry.Name;
}
