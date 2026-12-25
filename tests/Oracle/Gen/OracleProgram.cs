using LinqLite.Emit;
using Neemle.LinqLite.Tools;

namespace LinqLite.Oracle;

// Source is the program in pieces that end at a line end, written anew at each reading: no string can hold the whole.
public sealed record OracleProgram(
    IEnumerable<string> Source,
    int Chains,
    int Interceptors,
    int Intercepted,
    int Refused,
    IReadOnlyList<string> Modes,
    IReadOnlyList<string> Refusals,
    int Records,
    IReadOnlyList<string> Ids)
{
    internal IReadOnlyList<ListedChain> Listed { get; private init; } = [];

    public static OracleProgram Build() => Build(OracleSet.Default);

    internal static OracleProgram Build(OracleSet set) => Build(set, OracleShardLine.Whole);

    internal static OracleProgram Build(OracleSet set, ShardSpec shard)
    {
        var all = set.Chains();
        CheckChains(set, all);
        var split = all.ToLookup(chain => shard.Owns(chain.Shape.Key));
        var chains = split[true].ToList();
        var source = ProgramWriter.Chunks(chains);
        CheckMethods(set, split[false], source);
        var sites = ChainGroups.From(chains).SelectMany(group => group.Sites).ToList();
        var accepted = sites.Where(site => site.Accepted).ToList();
        var interceptors = accepted.Sum(site => site.Interceptors);
        return new OracleProgram(
            source,
            sites.Count,
            interceptors,
            accepted.Count,
            sites.Count - accepted.Count,
            ModeLines(set),
            RefusalLines(sites),
            chains.Count,
            chains.Select(chain => chain.Id).ToList())
        {
            Listed = ChainListing.Of(chains),
        };
    }

    private static void CheckChains(OracleSet set, IReadOnlyList<ChainSpec> chains)
    {
        var expected = ExpectedCount.From(set);
        if (chains.Count != expected)
        {
            throw new InvalidOperationException("The walk wrote " + chains.Count + " chains but the unit table gives "
                + expected);
        }

        var duplicates = chains.GroupBy(chain => chain.Id).Where(group => group.Count() > 1).Select(group => group.Key)
            .ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException("Chain ids repeat: " + string.Join(", ", duplicates));
        }

        var reached = ReachedBranches.From(chains);
        var uncovered = Coverage.Required(set).Where(branch => !reached.Contains(branch)).ToList();
        if (uncovered.Count > 0)
        {
            throw new InvalidOperationException("Emitter branches no corpus entry reaches: "
                + string.Join("; ", uncovered));
        }
    }

    private static void CheckMethods(OracleSet set, IEnumerable<ChainSpec> otherShards, IEnumerable<string> source)
    {
        var methods = source.Sum(chunk => chunk.Split("private static string C").Length - 1);
        var expected = ExpectedCount.Methods(set) - ChainGroups.From(otherShards).Count;
        if (methods != expected)
        {
            throw new InvalidOperationException(
                "The source holds " + methods + " chain methods but the table gives " + expected);
        }
    }

    private static List<string> ModeLines(OracleSet set)
    {
        var table = ChainWalk.TableShapes().Count;
        var lines = new List<string> { "mode: Table all " + table + " of " + table };
        lines.AddRange(set.Families.Select(selection => selection.Line));
        return lines;
    }

    private static List<string> RefusalLines(IReadOnlyList<Site> sites) => sites
        .Where(site => !site.Accepted)
        .GroupBy(site => site.Refusal + " " + site.Text + " " + site.LinkText)
        .Select(group => group.Key + " " + group.Count())
        .Order(StringComparer.Ordinal)
        .ToList();
}
