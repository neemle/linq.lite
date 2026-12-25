using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardRunTests : IDisposable
{
    private static readonly string Prefix = typeof(Fnv1a64Tests).FullName + ".";

    private readonly string directory = Path.Join(Path.GetTempPath(), "shard-run-" + Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData(ShardRun.DefaultBudget)]
    [InlineData(150)]
    public void TheSelectedCasesOfACheapClassRunExactlyAsSelectedWhateverTheBatching(int budget)
    {
        var ids = CheapIds();

        var run = ShardRun.Execute(new ShardRunPlan(OwnListing.Executable(), directory, "0", ids, budget));

        Assert.Equal(0, run.ExitCode);
        Assert.Equal(ids.Count, run.Totals.Total);
        Assert.True(run.Totals.Clean);
        Assert.Equal(ArgumentBatches.Split(ids, budget).Count, Directory.GetFiles(directory, "*.xml").Length);
        Assert.Equal(ArgumentBatches.Split(ids, budget).Count, Directory.GetFiles(directory, "*.trx").Length);
    }

    [Fact]
    public void ACaseSetApartRunsOnceInARunOfItsOwnAfterTheOthers()
    {
        var ids = CheapIds();
        var plan = new ShardRunPlan(OwnListing.Executable(), directory, "0", ids[1..], ShardRun.DefaultBudget)
        {
            Apart = ids[..1],
        };

        var run = ShardRun.Execute(plan);

        Assert.Equal(0, run.ExitCode);
        Assert.Equal(ids.Count, run.Totals.Total);
        Assert.Equal(1, RunTotals.Read(Path.Join(directory, "result-0-1.xml")).Total);
    }

    [Fact]
    public void TheCasesThatRunApartAreTestsOfThisProject()
    {
        Assert.Contains(OwnListing.Cases, ShardApart.Owns);
        Assert.DoesNotContain(OwnListing.Cases.Where(c => c.DisplayName.StartsWith(Prefix, StringComparison.Ordinal)),
            ShardApart.Owns);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(22)]
    public void EachLeadingShardTakesItsShareOfTheCasesThatRunApartAndNothingElse(int count)
    {
        var listing = OwnListing.Cases;
        var apart = listing.Where(ShardApart.Owns).Select(c => c.Id).Order(StringComparer.Ordinal).ToList();
        var lanes = Math.Min(count - 2, 8);

        var leading = Enumerable.Range(0, lanes).Select(index => new ShardSpec(index, count).Select(listing)).ToList();

        Assert.Equal(64, apart.Count);
        Assert.All(leading, shard => Assert.Equal(8, shard.Count));
        Assert.All(leading.SelectMany(shard => shard), test => Assert.Contains(test.Id, apart));
        Assert.Equal(8 * lanes, leading.SelectMany(shard => shard).Select(test => test.Id).Distinct().Count());
    }

    [Fact]
    public void AnIdTheRunnerDoesNotKnowRunsNothingAndStillExitsZeroSoTheTotalsMustBeChecked()
    {
        var run = ShardRun.Execute(new ShardRunPlan(OwnListing.Executable(), directory, "0", ["unknown"], 1000));

        Assert.Equal(0, run.ExitCode);
        Assert.Equal(0, run.Totals.Total);
    }

    [Fact]
    public void AShardManifestOfARealRunPassesTheGateOnlyWhenTheWholeListingIsCovered()
    {
        var ids = CheapIds();
        var run = ShardRun.Execute(new ShardRunPlan(OwnListing.Executable(), directory, "0", ids, 1000));
        var listing = OwnListing.Cases;
        var selected = listing.Where(c => ids.Contains(c.Id)).ToList();
        var shard = ShardManifest.Of(ShardManifests.Own, new ShardSpec(0, 1), listing, selected, run.Totals);

        Assert.Empty(ShardChecks.Run(shard));
        Assert.NotEmpty(ShardChecks.Problems([shard]));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    private static List<string> CheapIds()
    {
        var cases = OwnListing.Cases.Where(c => c.DisplayName.StartsWith(Prefix, StringComparison.Ordinal)).ToList();
        Assert.True(cases.Count > 2);
        return cases.Select(c => c.Id).ToList();
    }
}
