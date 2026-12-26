namespace Neemle.LinqLite.Tools;

internal sealed record TestCase(string Id, string DisplayName)
{
    // Cases of one fixture take one shard, to build it once; heavy cases of a method with a turn are dealt.
    public string? Fixture { get; init; }

    public string ShardKey => Fixture ?? DisplayName;

    public int? Turn { get; init; }
}
