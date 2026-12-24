using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListingDigestTests
{
    [Fact]
    public void TheDigestOfTheRealListingDoesNotDependOnTheOrderOfTheCases()
    {
        var listing = OwnListing.Cases;

        Assert.Equal(ListingDigest.Of(listing), ListingDigest.Of(listing.Reverse()));
    }

    [Fact]
    public void ASecondReadOfTheRealListingGivesTheDigestOfTheFirst()
    {
        var again = TestListing.Read(OwnListing.Executable());

        Assert.Equal(ListingDigest.Of(OwnListing.Cases), ListingDigest.Of(again));
    }

    [Fact]
    public void AListingThatLacksACaseNamesItDifferentlyOrShardsItDifferentlyHasAnotherDigest()
    {
        var listing = OwnListing.Cases;
        var renamed = listing.Select((c, i) => i == 0 ? c with { DisplayName = c.DisplayName + "x" } : c);
        var moved = listing.Select((c, i) => i == 0 ? c with { Fixture = c.ShardKey + "x" } : c);
        var turned = listing.Select((c, i) => i == 0 ? c with { Turn = (c.Turn ?? 0) + 1 } : c);

        Assert.NotEqual(ListingDigest.Of(listing), ListingDigest.Of(listing.Skip(1)));
        Assert.NotEqual(ListingDigest.Of(listing), ListingDigest.Of(renamed));
        Assert.NotEqual(ListingDigest.Of(listing), ListingDigest.Of(moved));
        Assert.NotEqual(ListingDigest.Of(listing), ListingDigest.Of(turned));
    }
}
