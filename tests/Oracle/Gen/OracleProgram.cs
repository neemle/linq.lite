using LinqLite.Emit;

namespace LinqLite.Oracle;

public sealed record OracleProgram(
    string Source,
    int Chains,
    int Interceptors,
    int Intercepted,
    int Refused,
    IReadOnlyList<string> Modes,
    IReadOnlyList<string> Refusals,
    int Records)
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
            throw new InvalidOperationException("The source holds " + methods + " chain methods but the table gives " + expected);
        }

        var sites = chains.SelectMany(chain => chain.Sites).ToList();
        var accepted = sites.Where(site => site.Fold.Accepted).ToList();
        var interceptors = accepted.Sum(site => site.Operators.Count + 1);
        return new OracleProgram(
            source,
            sites.Count,
            interceptors,
            accepted.Count,
            sites.Count - accepted.Count,
            ModeLines(set),
            RefusalLines(sites),
            chains.Count);
    }

    private static List<string> ModeLines(OracleSet set)
    {
        var table = ChainWalk.TableShapes().Count;
        var lines = new List<string> { "mode: Table all " + table + " of " + table };
        lines.AddRange(set.Families.Select(selection => selection.Line));
        return lines;
    }

    private static List<string> RefusalLines(IReadOnlyList<Shape> sites) => sites
        .Where(site => !site.Fold.Accepted)
        .GroupBy(site => site.Fold.Refusal + " " + site.Text + " " + site.LinkName(site.Fold.FailingLink))
        .Select(group => group.Key + " " + group.Count())
        .Order(StringComparer.Ordinal)
        .ToList();
}
