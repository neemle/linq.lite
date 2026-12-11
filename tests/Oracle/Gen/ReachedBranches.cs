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
        else if (situation == Situation.OverflowTail && chain.Terminal == TerminalKind.Sum && found.State is { } state)
        {
            branches.Add(Branches.TableOverflowTail(state));
        }
        else if (situation == Situation.NullSource)
        {
            branches.Add(Branches.NullSource(chain.Root, chain.Operators[0]));
        }
        else if (LastNullLink(chain) is { } link)
        {
            branches.Add(Branches.Argument(chain.Root, link.Op, link.Index == 0));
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
        else if (chain.Entry.Situation == Situation.OverflowTail && chain.Terminal == TerminalKind.Sum)
        {
            branches.Add(Branches.OverflowTail(chain.Family, chain.Shape));
        }
        else if (LastNullLink(chain) is { } link)
        {
            branches.Add(Branches.NullAt(chain.Root, link.Op, link.Index));
        }
    }

    private static (OperatorKind Op, int Index)? LastNullLink(ChainSpec chain)
    {
        if (chain.Entry.NullLambda is not { } op)
        {
            return null;
        }

        var index = chain.Operators.ToList().LastIndexOf(op);
        return index >= 0 ? (op, index) : null;
    }
}
