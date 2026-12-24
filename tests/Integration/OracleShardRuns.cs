using LinqLite.Oracle;

namespace LinqLite.Integration.Tests;

public sealed class OracleShardRuns
{
    public const int Count = 3;

    private readonly IReadOnlySet<string> known = OracleSet.Default.Chains().Select(chain => chain.Id).ToHashSet();

    public OracleShardRuns()
    {
        Whole = OracleGeneratorRun.With();
        Shards = Enumerable.Range(0, Count).Select(index => OracleGeneratorRun.Shard(index, Count)).ToList();
    }

    internal OracleGeneratorRun Whole { get; }

    internal IReadOnlyList<OracleGeneratorRun> Shards { get; }

    internal IReadOnlyList<string> Records(OracleGeneratorRun run)
    {
        return OracleGeneratorRun.Ids(run.Source, known).Select(id => id + "\tresult").ToList();
    }
}
