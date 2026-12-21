using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardPartitionTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(8)]
    [InlineData(9)]
    public void EveryRealTestCaseBelongsToExactlyOneShardOfAnyCount(int count)
    {
        var listing = OwnListing.Cases;
        var shards = Enumerable.Range(0, count).Select(i => new ShardSpec(i, count)).ToList();

        foreach (var testCase in listing)
        {
            Assert.Single(shards, shard => shard.Owns(testCase.DisplayName));
        }

        var union = shards.SelectMany(shard => listing.Where(c => shard.Owns(c.DisplayName))).Select(c => c.Id);
        Assert.Equal(listing.Select(c => c.Id).Order(StringComparer.Ordinal), union.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void TheRowsOfTheLargestTheoryAreSpreadOverEveryShard()
    {
        var byMethod = OwnListing.Cases.GroupBy(c => c.DisplayName.Split('(')[0]);
        var largest = byMethod.OrderByDescending(g => g.Count()).First();
        var shards = Enumerable.Range(0, 4).Select(i => new ShardSpec(i, 4)).ToList();

        Assert.All(shards, shard => Assert.Contains(largest, c => shard.Owns(c.DisplayName)));
    }
}
