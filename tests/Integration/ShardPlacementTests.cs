using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardPlacementTests
{
    private const string Sharing = "LinqLite.Integration.Tests.OracleSharingTests.M";

    private const string Documents = "LinqLite.Integration.Tests.OracleDocumentsTests.M";

    private static readonly List<TestCase> Listing =
    [
        new("sharing", Sharing),
        new("reader0", "N.R.First") { Fixture = "OracleRecords" },
        new("reader1", "N.R.Second") { Fixture = "OracleRecords" },
        new("documents", Documents),
        .. Enumerable.Range(0, 7).Select(turn => new TestCase("part" + turn, "N.P.M(" + turn + ")") { Turn = turn }),
        .. Enumerable.Range(0, 9).Select(plain => new TestCase("plain" + plain, "N.C.M" + plain)),
    ];

    private static List<IReadOnlyList<TestCase>> Shards(IReadOnlyList<TestCase> listing, int count) =>
        [.. Enumerable.Range(0, count).Select(index => new ShardSpec(index, count).Select(listing))];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(9)]
    public void EveryCaseIsSelectedByExactlyOneShard(int count)
    {
        var selected = Shards(Listing, count).SelectMany(shard => shard).Select(test => test.Id);

        Assert.Equal(Listing.Select(test => test.Id).Order(StringComparer.Ordinal),
            selected.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void TheSharingTestAndEachHeavyFixtureTakeAShardOfTheirOwn()
    {
        var shards = Shards(Listing, 6);

        Assert.Equal(["sharing"], shards[0].Select(test => test.Id));
        Assert.Equal(["documents"], shards[1].Select(test => test.Id));
        Assert.Equal(["reader0", "reader1"], shards[2].Select(test => test.Id));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(9)]
    public void CasesWithATurnAreDealtEvenlyOverTheOtherShards(int count)
    {
        var dealt = Shards(Listing, count).Skip(3).Select(shard => shard.Count(test => test.Turn is not null)).ToList();

        Assert.Equal(Listing.Count(test => test.Turn is not null), dealt.Sum());
        Assert.True(dealt.Max() - dealt.Min() <= 1);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(6)]
    [InlineData(17)]
    public void TheCasesOfTheJobOfTheirOwnAreTheLastShardAndTheOthersShareTheRest(int count)
    {
        List<TestCase> matrix =
        [
            .. Enumerable.Range(0, 3)
                .Select(cell => new TestCase("cell" + cell, "N.M.Cell(" + cell + ")") { Fixture = ShardApart.OwnJob }),
        ];

        var shards = Shards([.. Listing, .. matrix], count);

        Assert.Equal(matrix, shards[^1]);
        Assert.Equal(Shards(Listing, count - 1), shards.Take(count - 1));
    }

    // The job test-matrix runs the last shard: without this trait the cells would go back among the others.
    [Fact]
    public void TheCompileMatrixIsInTheListingAsTheJobOfItsOwn()
    {
        var cells = OwnListing.Cases.Where(test => test.Fixture == ShardApart.OwnJob).ToList();

        Assert.Equal(CompileMatrixTests.Cells.Count, cells.Count);
        Assert.All(
            cells,
            cell => Assert.Contains(nameof(CompileMatrixTests), cell.DisplayName, StringComparison.Ordinal));
    }

    [Fact]
    public void TheSharingAndDocumentsCasesTakeShardsOfTheirOwnByTheirTurn()
    {
        List<TestCase> parts =
        [
            .. Enumerable.Range(0, 32).Select(part => new TestCase("part" + part, Sharing) { Turn = part % 16 }),
            .. Enumerable.Range(0, 32).Select(part => new TestCase("tree" + part, Documents) { Turn = part }),
        ];

        var shards = Shards([.. parts, new("plain", "N.C.M")], 9);

        Assert.All(shards.Take(4), (shard, lane) => Assert.Equal(
            Enumerable.Range(0, 4).SelectMany(turn => new[] { lane + (4 * turn), lane + (4 * turn) }),
            shard.Select(test => test.Turn!.Value).Order()));
        Assert.All(shards.Skip(4).Take(4), (shard, lane) => Assert.Equal(
            Enumerable.Range(0, 8).Select(turn => lane + (4 * turn)),
            shard.Select(test => test.Turn!.Value).Order()));
        Assert.Equal(["plain"], shards[8].Select(test => test.Id));
    }

    [Fact]
    public void TheListingGivesEveryPartBuildItsOwnTurn()
    {
        var turns = OwnListing.Cases.Where(test => !ShardApart.Owns(test)).Select(test => test.Turn).OfType<int>()
            .Order().ToList();

        Assert.Equal(OracleParts.Indexes, turns);
    }

    [Theory]
    [InlineData("""[{"ID":"aa11","DisplayName":"N.C.M","Traits":{"ShardTurn":["x"]}}]""")]
    [InlineData("""[{"ID":"aa11","DisplayName":"N.C.M","Traits":{"ShardTurn":["1","2"]}}]""")]
    public void ATurnThatIsNotOneNumberIsRefusedByName(string listing)
    {
        var failure = Assert.Throws<ToolFailure>(() => TestListing.Parse(listing));

        GateAssert.Names(failure.Message, "N.C.M");
    }
}
