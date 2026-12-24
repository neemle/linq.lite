using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardFixtureTests
{
    private const string Listed =
        """[{"DisplayName":"N.C.M","ID":"aa11","Traits":{"SharedFixture":["F"]}},"""
        + """{"DisplayName":"N.D.M","ID":"bb22","Traits":{"SharedFixture":["F"]}},"""
        + """{"DisplayName":"N.E.M","ID":"cc33","Traits":{"Other":["x"]}},"""
        + """{"DisplayName":"N.G.M","ID":"dd44"}]""";

    [Fact]
    public void TheCasesOfOneFixtureShareItsShardKeyAndTheOtherCasesKeepTheirName()
    {
        var cases = TestListing.Parse(Listed);

        Assert.Equal(["F", "F", "N.E.M", "N.G.M"], cases.Select(c => c.ShardKey));
    }

    [Theory]
    [InlineData("""[{"ID":"aa11","DisplayName":"N.C.M","Traits":{"SharedFixture":["F","G"]}}]""")]
    [InlineData("""[{"ID":"aa11","DisplayName":"N.C.M","Traits":{"SharedFixture":[""]}}]""")]
    public void ACaseThatDoesNotNameExactlyOneFixtureIsRefusedByName(string listing)
    {
        var failure = Assert.Throws<ToolFailure>(() => TestListing.Parse(listing));

        GateAssert.Names(failure.Message, "N.C.M");
    }

    [Theory]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(9)]
    public void OneShardSelectsEveryCaseOfAFixtureAndEveryCaseIsSelectedOnce(int count)
    {
        var listing = OwnListing.Cases;

        var shards = Enumerable.Range(0, count).Select(i => new ShardSpec(i, count).Select(listing)).ToList();

        Assert.Equal(
            listing.Select(c => c.Id).Order(StringComparer.Ordinal),
            shards.SelectMany(shard => shard).Select(c => c.Id).Order(StringComparer.Ordinal));
        Assert.All(
            listing.Select(c => c.Fixture).OfType<string>().Distinct(),
            fixture => Assert.Single(Enumerable.Range(0, count), i => shards[i].Any(c => c.Fixture == fixture)));
    }

    [Fact]
    public void EveryTestFileThatReadsTheOracleRecordsListsACaseUnderThatFixture()
    {
        var sources = Path.Join(RepoRoot.Find(), "tests", "Integration");
        var readers = Directory.EnumerateFiles(sources, "*Tests.cs")
            .Where(path => File.ReadAllText(path).Contains(nameof(OracleRecords) + ".", StringComparison.Ordinal))
            .Select(path => typeof(ShardFixtureTests).Namespace + "." + Path.GetFileNameWithoutExtension(path) + ".")
            .ToList();

        var marked = OwnListing.Cases.Where(c => c.Fixture == nameof(OracleRecords)).Select(c => c.DisplayName)
            .ToList();

        Assert.NotEmpty(readers);
        Assert.All(
            readers,
            reader => Assert.Contains(marked, name => name.StartsWith(reader, StringComparison.Ordinal)));
    }
}
