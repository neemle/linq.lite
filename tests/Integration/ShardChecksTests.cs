using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardChecksTests
{
    private readonly IReadOnlyList<TestCase> listing = OwnListing.Cases;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(7)]
    public void ShardsBuiltByTheRuleFromTheRealListingLeaveNoProblem(int count)
    {
        var shards = ShardManifests.Complete(listing, count);

        Assert.Empty(ShardChecks.Problems(shards));
        Assert.Equal(listing.Count, shards.Sum(s => s.Totals.Total));
    }

    [Fact]
    public void NoManifestAtAllIsAProblem()
    {
        Assert.NotEmpty(ShardChecks.Problems([]));
    }

    [Fact]
    public void AMissingShardIsNamedAndTheRunTotalFallsShortOfTheListing()
    {
        var shards = ShardManifests.Complete(listing, 4);
        shards.RemoveAt(2);

        var problems = ShardChecks.Problems(shards);

        Mentioned(problems, "shard 2 of 4 is missing");
        Mentioned(problems, $"the shards ran {shards.Sum(s => s.Totals.Total)} test cases and the listing holds");
    }

    [Fact]
    public void AShardIndexTwiceIsAProblemAndTheRunTotalPassesTheListing()
    {
        var shards = ShardManifests.Complete(listing, 4);
        shards.Add(shards[1]);

        var problems = ShardChecks.Problems(shards);

        Mentioned(problems, "shard 1 appears more than once");
        Mentioned(problems, "test cases and the listing holds");
    }

    [Fact]
    public void ShardsOfDifferentCountsAreAProblem()
    {
        var shards = ShardManifests.Complete(listing, 4);
        shards[0] = shards[0] with { Shard = new ShardSpec(0, 3) };

        Mentioned(ShardChecks.Problems(shards), "do not agree on one shard count");
    }

    [Fact]
    public void ShardsThatSawDifferentListingsAreAProblem()
    {
        var shards = ShardManifests.Complete(listing, 4);
        var other = shards[3].Listing with { Digest = ListingDigest.Of(listing.Skip(1)) };
        shards[3] = shards[3] with { Listing = other };

        Mentioned(ShardChecks.Problems(shards), "did not see the same test listing");
    }

    [Fact]
    public void ShardsThatListedDifferentNumbersOfCasesAreAProblem()
    {
        var shards = ShardManifests.Complete(listing, 4);
        var other = shards[1].Listing with { Count = shards[1].Listed + 1 };
        shards[1] = shards[1] with { Listing = other };

        Mentioned(ShardChecks.Problems(shards), "listed different numbers of test cases");
    }

    [Fact]
    public void AShardThatRanOtherThanItSelectedIsAProblemInEitherDirection()
    {
        var shards = ShardManifests.Complete(listing, 4);
        shards[0] = shards[0] with { Totals = ShardManifests.Clean(shards[0].Selected - 1) };
        shards[1] = shards[1] with { Totals = ShardManifests.Clean(shards[1].Selected + 1) };

        var problems = ShardChecks.Problems(shards);

        Mentioned(problems, $"shard 0 selected {shards[0].Selected} test cases and ran {shards[0].Selected - 1}");
        Mentioned(problems, $"shard 1 selected {shards[1].Selected} test cases and ran {shards[1].Selected + 1}");
    }

    [Theory]
    [InlineData(1, 0, 0, 0)]
    [InlineData(0, 1, 0, 0)]
    [InlineData(0, 0, 1, 0)]
    [InlineData(0, 0, 0, 1)]
    public void AShardWithAnErrorAFailureASkipOrAnUnrunCaseIsAProblemEvenWhenTheTotalsAgree(
        int errors,
        int failed,
        int skipped,
        int notRun)
    {
        var shards = ShardManifests.Complete(listing, 4);
        var total = shards[2].Totals.Total;
        shards[2] = shards[2] with { Totals = new RunTotals(total, errors, failed, skipped, notRun) };

        Mentioned(ShardChecks.Problems(shards), $"shard 2 ended with {errors} errors, {failed} failed");
    }

    [Fact]
    public void AShardThatSelectedNothingIsAProblemOfItsOwn()
    {
        var shards = ShardManifests.Complete(listing, 4);
        var none = shards[3].Selection with { Count = 0 };
        shards[3] = shards[3] with { Selection = none, Totals = ShardManifests.Clean(0) };

        Mentioned(ShardChecks.Problems(shards), "shard 3 selected no test case");
    }

    private static void Mentioned(IReadOnlyList<string> problems, string text)
    {
        Assert.Contains(problems, p => p.Contains(text, StringComparison.Ordinal));
    }
}
