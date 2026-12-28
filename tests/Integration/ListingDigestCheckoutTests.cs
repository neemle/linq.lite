// Shard jobs check the tree out under different paths, and xunit derives the id of a case from that path.
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListingDigestCheckoutTests
{
    [Fact]
    public void TwoListingsThatDifferOnlyByTheIdsOfTheirCasesHaveOneDigest()
    {
        var listing = OwnListing.Cases;
        var elsewhere = listing.Select(c => c with { Id = c.Id + "x" });

        Assert.Equal(ListingDigest.Of(listing), ListingDigest.Of(elsewhere));
    }

    [Fact]
    public void ACaseListedTwiceUnderTwoIdsStillCountsTwice()
    {
        var listing = OwnListing.Cases;
        var twice = listing.Append(listing[0] with { Id = listing[0].Id + "x" });

        Assert.NotEqual(ListingDigest.Of(listing), ListingDigest.Of(twice));
    }
}
