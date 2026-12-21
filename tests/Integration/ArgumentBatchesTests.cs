using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ArgumentBatchesTests
{
    [Theory]
    [InlineData(100)]
    [InlineData(5_000)]
    [InlineData(100_000)]
    [InlineData(ShardRun.DefaultBudget)]
    public void TheRealIdsFallIntoBatchesThatKeepOrderAndNeverPassTheBudget(int budget)
    {
        var ids = OwnListing.Cases.Select(c => c.Id).ToList();

        var batches = ArgumentBatches.Split(ids, budget);

        Assert.Equal(ids, batches.SelectMany(b => b));
        Assert.All(batches, batch => Assert.NotEmpty(batch));
        Assert.All(batches.Where(b => b.Count > 1), batch => Assert.True(batch.Sum(id => id.Length + 5) <= budget));
    }

    [Fact]
    public void AllIdsOfAShardFitOneBatchWhenTheBudgetIsLargeEnoughAndSeveralWhenItIsNot()
    {
        var ids = OwnListing.Cases.Select(c => c.Id).ToList();
        var need = ids.Sum(id => id.Length + 5);

        Assert.Single(ArgumentBatches.Split(ids, need));
        Assert.Equal(2, ArgumentBatches.Split(ids, need - 1).Count);
    }

    [Fact]
    public void NoIdsGiveNoBatchAndAnIdBeyondTheBudgetStillGetsABatchOfItsOwn()
    {
        Assert.Empty(ArgumentBatches.Split([], 10));
        Assert.Equal(2, ArgumentBatches.Split(["a-very-long-value", "b-very-long-value"], 3).Count);
    }
}
