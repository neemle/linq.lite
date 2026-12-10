using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ChainWalk
{
    public static IReadOnlyList<ChainSpec> All()
    {
        var chains = new List<ChainSpec>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            var paths = StatePaths.From(UnitTable.Start(root));
            foreach (var state in UnitTable.States.Where(paths.ContainsKey))
            {
                foreach (var length in Corpus.Lengths)
                {
                    chains.AddRange(Chains(root, state, paths, length));
                }
            }
        }

        return chains;
    }

    private static IEnumerable<ChainSpec> Chains(RootKind root, UnitState state, IReadOnlyDictionary<UnitState, IReadOnlyList<OperatorKind>> paths, int length)
    {
        foreach (var op in Enum.GetValues<OperatorKind>())
        {
            var next = state.Next(op);
            if (next is not null)
            {
                yield return new ChainSpec(Id(state, op, length), root, state, [.. paths[state], op], FirstAnswer(next), length);
            }
        }

        foreach (var terminal in Enum.GetValues<TerminalKind>())
        {
            if (state.Answer(terminal) is not null)
            {
                yield return new ChainSpec(Id(state, terminal, length), root, state, paths[state], terminal, length);
            }
        }
    }

    private static TerminalKind FirstAnswer(UnitState state) =>
        Enum.GetValues<TerminalKind>().First(terminal => state.Answer(terminal) is not null);

    private static string Id(UnitState state, Enum step, int length) => state.Name + "." + step + ".n" + length;
}
