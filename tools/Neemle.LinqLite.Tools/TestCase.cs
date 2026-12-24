namespace Neemle.LinqLite.Tools;

internal sealed record TestCase(string Id, string DisplayName)
{
    // The expensive fixture the case shares with other cases of one test process, if the case declares one.
    public string? Fixture { get; init; }

    // Cases of one fixture take one shard, so that a run builds the fixture in one shard and not in each of them.
    public string ShardKey => Fixture ?? DisplayName;

    // The place of the case among the heavy cases of its method, if it declares one: such cases are dealt in turn.
    public int? Turn { get; init; }
}
