using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ReachedBranches
{
    public static IReadOnlySet<string> From(IEnumerable<ChainSpec> chains)
    {
        var branches = new HashSet<string>();
        foreach (var chain in chains)
        {
            if (chain.Family == ChainFamily.Table)
            {
                AddTable(branches, chain);
            }
            else
            {
                AddFamily(branches, chain);
            }
        }

        return branches;
    }

    private static void AddTable(HashSet<string> branches, ChainSpec chain)
    {
        var found = chain.Fold;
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

    private static void AddFamily(HashSet<string> branches, ChainSpec chain)
    {
        foreach (var site in chain.Sites.Where(site => !site.Fold.Accepted))
        {
            branches.Add(Branches.Refused(site, site.Fold));
        }

        if (!chain.Fold.Accepted)
        {
            return;
        }

        if (Branches.Sources.Contains(chain.Entry.Situation))
        {
            branches.Add(Branches.Intercepted(chain.Family, chain.Shape, chain.Entry.Situation));
        }
        else if (chain.Entry.NullLambda is { } op && chain.Operators.ToList().LastIndexOf(op) is var index and >= 0)
        {
            branches.Add(Branches.NullAt(chain.Root, op, index));
        }
    }
}
