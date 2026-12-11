using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ReachedBranches
{
    public static IReadOnlySet<string> From(IEnumerable<ChainSpec> chains)
    {
        var branches = new HashSet<string>();
        foreach (var chain in chains)
        {
            var found = UnitTable.Fold(chain.Root, chain.Operators, chain.Terminal);
            var situation = chain.Entry.Situation;
            if (found.State?.Answer(chain.Terminal) is { } emission && Branches.Sources.Contains(situation))
            {
                branches.Add(Branches.Terminal(found.State, chain.Terminal, emission, chain.Operators, situation));
            }
            else if (situation == Situation.NullSource)
            {
                branches.Add(Branches.NullSource(chain.Root, chain.Operators[0]));
            }
            else if (chain.Entry.NullLambda is { } op && chain.Operators.ToList().LastIndexOf(op) is var index and >= 0)
            {
                branches.Add(Branches.Argument(chain.Root, op, index == 0));
            }
        }

        return branches;
    }
}
