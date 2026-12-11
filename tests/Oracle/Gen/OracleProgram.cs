using LinqLite.Emit;

namespace LinqLite.Oracle;

public sealed record OracleProgram(string Source, int Chains, int Interceptors, int Intercepted, int Refused, IReadOnlyList<string> Modes, IReadOnlyList<string> Refusals)
{
    public static OracleProgram Build() => Build(Sampling.Cap);

    public static OracleProgram Build(int cap) => Build(OracleSet.Of(cap, []));

    internal static OracleProgram Build(OracleSet set)
    {
        var chains = set.Chains();
        var expected = ExpectedCount.From(set);
        if (chains.Count != expected)
        {
            throw new InvalidOperationException("The walk wrote " + chains.Count + " chains but the unit table gives " + expected);
        }

        var duplicates = chains.GroupBy(chain => chain.Id).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException("Chain ids repeat: " + string.Join(", ", duplicates));
        }

        var reached = ReachedBranches.From(chains);
        var uncovered = Coverage.Required(set).Where(branch => !reached.Contains(branch)).ToList();
        if (uncovered.Count > 0)
        {
            throw new InvalidOperationException("Emitter branches no corpus entry reaches: " + string.Join("; ", uncovered));
        }

        var source = ProgramWriter.Write(chains);
        var methods = source.Split("private static string C").Length - 1;
        if (methods != expected)
        {
            throw new InvalidOperationException("The source holds " + methods + " chain methods but the unit table gives " + expected);
        }

        var accepted = chains.Where(chain => chain.Fold.Accepted).ToList();
        return new OracleProgram(source, chains.Count, accepted.Sum(chain => chain.Operators.Count + 1), accepted.Count, chains.Count - accepted.Count, ModeLines(set), RefusalLines(chains));
    }

    private static List<string> ModeLines(OracleSet set)
    {
        var table = ChainWalk.TableShapes().Count;
        var lines = new List<string> { "mode: Table all " + table + " of " + table };
        lines.AddRange(set.Families.Select(selection => selection.Line));
        return lines;
    }

    private static List<string> RefusalLines(IReadOnlyList<ChainSpec> chains) => chains
        .Where(chain => !chain.Fold.Accepted)
        .GroupBy(chain => chain.Fold.Refusal + " " + chain.Shape.Text + " " + chain.Shape.LinkName(chain.Fold.FailingLink))
        .Select(group => group.Key + " " + group.Count())
        .Order(StringComparer.Ordinal)
        .ToList();
}
