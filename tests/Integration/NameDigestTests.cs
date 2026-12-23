using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class NameDigestTests
{
    private static readonly string Zero = new('0', 64);

    [Fact]
    public void TheDigestOfTheRealListingDoesNotDependOnTheOrderOfTheNames()
    {
        var names = OwnListing.Cases.Select(c => c.DisplayName).ToList();

        Assert.Equal(NameDigest.Of(names), NameDigest.Of(names.AsEnumerable().Reverse()));
    }

    [Fact]
    public void ANameThatAppearsTwiceCountsTwice()
    {
        var once = NameDigest.Of(["a", "b"]);
        var twice = NameDigest.Of(["a", "a", "b"]);

        Assert.NotEqual(once, twice);
        Assert.Equal(twice, NameDigest.Sum([once, NameDigest.Of(["a"])]));
    }

    [Fact]
    public void TheSelectionsOfEveryShardCountOfTheRealListingAddUpToTheListing()
    {
        var listing = OwnListing.Cases;
        var listed = NameDigest.Of(listing.Select(c => c.DisplayName));

        foreach (var count in Enumerable.Range(1, 6))
        {
            var specs = Enumerable.Range(0, count).Select(index => new ShardSpec(index, count));
            var selections = specs.Select(spec => Selection(listing, spec));

            Assert.Equal(listed, NameDigest.Sum(selections));
        }
    }

    [Fact]
    public void ReplacingASelectedNameByAnotherOfTheSameLegSizeBreaksTheSum()
    {
        var listing = OwnListing.Cases;
        var specs = Enumerable.Range(0, 3).Select(index => new ShardSpec(index, 3)).ToList();
        var listed = NameDigest.Of(listing.Select(c => c.DisplayName));
        var first = listing.Where(c => specs[0].Owns(c.DisplayName)).Select(c => c.DisplayName).ToList();
        var foreign = listing.First(c => !specs[0].Owns(c.DisplayName)).DisplayName;
        var swapped = first.Skip(1).Append(foreign);

        var sum = NameDigest.Sum([NameDigest.Of(swapped), Selection(listing, specs[1]), Selection(listing, specs[2])]);

        Assert.Equal(first.Count, swapped.Count());
        Assert.NotEqual(listed, sum);
    }

    [Fact]
    public void TheDigestIsAlwaysSixtyFourHexDigitsAndTheEmptySetIsZero()
    {
        Assert.Equal(Zero, NameDigest.Of([]));
        Assert.Equal(64, NameDigest.Of(["a"]).Length);
        Assert.True(NameDigest.IsValid(NameDigest.Of(OwnListing.Cases.Select(c => c.DisplayName))));
    }

    [Fact]
    public void TheSumWrapsAroundTwoToThePowerOfTwoHundredFiftySix()
    {
        var top = new string('F', 64);
        var one = new string('0', 63) + "1";

        Assert.Equal(Zero, NameDigest.Sum([top, one]));
        Assert.Equal(top, NameDigest.Sum([top, Zero]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ABC")]
    public void ADigestOfTheWrongLengthIsNotValid(string? digest)
    {
        Assert.False(NameDigest.IsValid(digest));
    }

    [Fact]
    public void ADigestWithACharacterThatIsNoHexDigitIsNotValid()
    {
        Assert.False(NameDigest.IsValid(new string('0', 63) + "G"));
        Assert.True(NameDigest.IsValid(new string('a', 64)));
    }

    private static string Selection(IReadOnlyList<TestCase> listing, ShardSpec spec)
    {
        return NameDigest.Of(listing.Where(c => spec.Owns(c.DisplayName)).Select(c => c.DisplayName));
    }
}
