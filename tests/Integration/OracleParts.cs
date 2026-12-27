using LinqLite.Oracle;
using Neemle.LinqLite.Tools;

namespace LinqLite.Integration.Tests;

internal static class OracleParts
{
    // One compilation of the whole program needs more memory than a CI runner has, and one of a 24th over 8 GB.
    private const int Count = 48;

    // One compilation of a part at a time: two of them exhaust the memory of a CI runner.
    public static Lock Gate { get; } = new();

    // The shards of the generator: disjoint and complete over the chains, so every record comes from one part.
    public static IEnumerable<OracleProgram> Programs => OracleProgram.Cut(OracleSet.Default, Count);

    public static IEnumerable<int> Indexes => Enumerable.Range(0, Count);

    public static OracleProgram Program(int index) =>
        OracleProgram.Build(OracleSet.Default, new ShardSpec(index, Count));
}
