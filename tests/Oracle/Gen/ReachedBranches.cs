using LinqLite.Emit;

namespace LinqLite.Oracle;

internal static class ReachedBranches
{
    public static IReadOnlySet<string> From(IEnumerable<ChainSpec> chains)
    {
        var branches = new HashSet<string>();
        foreach (var chain in chains)
        {
            Add(branches, chain);
        }

        return branches;
    }

    public static void Add(HashSet<string> branches, ChainSpec chain)
    {
        if (chain.Family == ChainFamily.Table)
        {
            AddTable(branches, chain);
            AddOperands(branches, chain);
        }
        else
        {
            AddFamily(branches, chain);
        }
    }

    private static void AddTable(HashSet<string> branches, ChainSpec chain)
    {
        var found = chain.Fold;
        var situation = chain.Entry.Situation;
        if (found.State?.Answer(chain.Terminal) is { } emission && Branches.Sources.Contains(situation))
        {
            branches.Add(Branches.Terminal(found.State, chain.Terminal, emission, chain.Operators, situation));
            branches.UnionWith(CountOutcomes.Reached(chain)
                .Select(collapsed => Branches.Outcome(found.State, chain.Terminal, collapsed)));
        }
        else if (situation == Situation.OverflowTail && chain.Terminal == TerminalKind.Sum && found.State is { } state)
        {
            branches.Add(Branches.TableOverflowTail(state));
        }
        else if (situation == Situation.NullSource)
        {
            branches.Add(Branches.NullSource(chain.Root, chain.Operators[0]));
        }
        else
        {
            AddTableNull(branches, chain);
        }
    }

    private static void AddOperands(HashSet<string> branches, ChainSpec chain)
    {
        if (chain.Shape.Operands is not [var operand] || !Branches.Sources.Contains(chain.Entry.Situation))
        {
            return;
        }

        if (chain.Entry.Situation == Situation.Empty)
        {
            branches.Add(Branches.Operand(chain.Root, operand, Branches.EmptyFirst));
        }

        var runs = ArgumentSlots.Tuples(chain.Shape, chain.Entry).Select(tuple => tuple[0]).ToList();
        if (runs.Contains(SlotValues.EmptyOperand))
        {
            branches.Add(Branches.Operand(chain.Root, operand, Branches.EmptySecond));
        }

        if (runs.Contains(SlotValues.NullOperand))
        {
            branches.Add(Branches.Operand(chain.Root, operand, Branches.NullSecond));
        }
    }

    private static void AddTableNull(HashSet<string> branches, ChainSpec chain)
    {
        if (Branches.Nulled(chain.Entry, chain.Terminal) is { } argument && chain.Fold.State is { } held)
        {
            branches.Add(Branches.TableNullTerminal(held, chain.Terminal, argument));
        }
        else if (LastNullLink(chain) is { } link)
        {
            branches.Add(Branches.Argument(chain.Root, link.Op, link.Index == 0));
        }
    }

    private static void AddFamily(HashSet<string> branches, ChainSpec chain)
    {
        foreach (var site in chain.Sites.Where(site => !site.Accepted))
        {
            branches.Add(Branches.Refused(site));
        }

        if (!chain.Accepted)
        {
            return;
        }

        if (chain.Entry.Situation == Situation.RootThrows)
        {
            branches.Add(Branches.RootThrows(chain.Family, chain.Shape));
        }
        else if (Branches.Sources.Contains(chain.Entry.Situation))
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
        else if (Branches.Nulled(chain.Entry, chain.Terminal) is { } argument)
        {
            branches.Add(Branches.NullTerminal(chain.Root, chain.Terminal, chain.Operators.Count, argument));
        }
    }

    private static (OperatorKind Op, int Index)? LastNullLink(ChainSpec chain)
    {
        var index = ChainText.LastAt(chain.Operators, chain.Entry.NullLambda);
        return index >= 0 ? (chain.Operators[index], index) : null;
    }
}
