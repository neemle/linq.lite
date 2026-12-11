using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainWalk
{
    public static IReadOnlyList<ChainSpec> All() => All(Corpus.Entries);

    public static IReadOnlyList<ChainSpec> All(IEnumerable<CorpusEntry> corpus)
    {
        var chains = new List<ChainSpec>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            var paths = StatePaths.From(UnitTable.Start(root));
            foreach (var state in UnitTable.States.Where(paths.ContainsKey))
            {
                foreach (var entry in corpus)
                {
                    chains.AddRange(Chains(root, state, paths, entry));
                }
            }
        }

        return chains;
    }

    private static IEnumerable<ChainSpec> Chains(RootKind root, UnitState state, IReadOnlyDictionary<UnitState, IReadOnlyList<OperatorKind>> paths, CorpusEntry entry)
    {
        foreach (var op in Enum.GetValues<OperatorKind>())
        {
            var next = state.Next(op);
            if (next is not null)
            {
                yield return new ChainSpec(Id(state, op, entry), root, state, [.. paths[state], op], LastAnswer(next), entry);
            }
        }

        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            if (state.Answer(terminal) is not null)
            {
                yield return new ChainSpec(Id(state, terminal, entry), root, state, paths[state], terminal, entry);
            }
        }
    }

    private static TerminalKind LastAnswer(UnitState state) =>
        Enum.GetValues<TerminalKind>().Last(terminal => state.Answer(terminal) is not null);

    private static string Id(UnitState state, Enum step, CorpusEntry entry) => state.Name + "." + step + "." + entry.Name;
}
