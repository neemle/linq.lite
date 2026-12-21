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
    public void AListingThatLacksACaseOrNamesItDifferentlyHasAnotherDigest()
    {
        var listing = OwnListing.Cases;
        var renamed = listing.Select((c, i) => i == 0 ? c with { DisplayName = c.DisplayName + "x" } : c);

        Assert.NotEqual(ListingDigest.Of(listing), ListingDigest.Of(listing.Skip(1)));
        Assert.NotEqual(ListingDigest.Of(listing), ListingDigest.Of(renamed));
    }
}
