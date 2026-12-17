using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardSpecTests
{
    [Fact]
    public void AnIndexAndACountAreParsed()
    {
        Assert.Equal(new ShardSpec(2, 4), ShardSpec.Parse("2/4"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("1/2/3")]
    [InlineData("a/4")]
    [InlineData("1/b")]
    [InlineData("-1/4")]
    [InlineData("+1/4")]
    [InlineData("4/4")]
    [InlineData("5/4")]
    [InlineData("0/0")]
    [InlineData(" 1/4")]
    public void ATextThatIsNotAnIndexBelowAPositiveCountIsRefused(string text)
    {
        Assert.Throws<ToolFailure>(() => ShardSpec.Parse(text));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(8)]
    [InlineData(9)]
    public void EveryRealScenarioNameBelongsToExactlyOneLegOfAnyCount(int count)
    {
        var names = InstrManifests.RealNames();
        var shards = Enumerable.Range(0, count).Select(i => new ShardSpec(i, count)).ToList();

        foreach (var name in names)
        {
            Assert.Single(shards, shard => shard.Owns(name));
        }

        var union = shards.SelectMany(shard => names.Where(shard.Owns)).ToList();
        Assert.Equal(names.Count, union.Count);
        Assert.Equal(names.Order(StringComparer.Ordinal), union.Order(StringComparer.Ordinal));
    }
}
