using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ShardGateTests
{
    private static IReadOnlyList<string> Gate(List<ShardManifest> manifests)
    {
        return ShardGate.Problems(ShardGateFixture.Channel, ShardGateFixture.Projects, manifests);
    }

    [Fact]
    public void TwoCompleteProjectsLeaveNoProblem()
    {
        Assert.Empty(Gate(ShardGateFixture.Both()));
    }

    [Fact]
    public void AProjectWithoutAnyManifestIsNamedEvenWhenTheOtherIsComplete()
    {
        var problems = Gate(ShardGateFixture.Integrations);

        GateAssert.Names(string.Join('\n', problems), "Allocation: no shard manifest was found");
        Assert.Single(problems);
    }

    [Fact]
    public void AMissingLegIsNamedWithItsProjectAndTheOtherProjectStaysQuiet()
    {
        var manifests = ShardGateFixture.Both();
        manifests.RemoveAll(m => m.Identity.Project == "Allocation" && m.Index == 1);

        var problems = Gate(manifests);

        Assert.All(problems, p => GateAssert.Names(p, "Allocation: "));
        GateAssert.Names(string.Join('\n', problems), "Allocation: shard 1 of 2 is missing");
    }

    [Fact]
    public void ALegRunWithAnotherIndexLeavesOneIndexTwiceAndAnotherMissing()
    {
        var manifests = ShardGateFixture.Integrations;
        manifests[2] = manifests[2] with { Shard = new ShardSpec(1, 4) };

        var text = string.Join('\n', Gate(manifests));

        GateAssert.Names(text, "Integration: shard 1 appears more than once");
        GateAssert.Names(text, "Integration: shard 2 of 4 is missing");
    }

    [Fact]
    public void ALegRunWithAnotherCountIsAProblemOfItsProject()
    {
        var manifests = ShardGateFixture.Allocations;
        manifests[1] = manifests[1] with { Shard = new ShardSpec(1, 3) };

        GateAssert.Names(string.Join('\n', Gate(manifests)), "Allocation: the shards do not agree on one shard count");
    }

    [Fact]
    public void ALegThatSawAnotherListingIsAProblemOfItsProject()
    {
        var manifests = ShardGateFixture.Integrations;
        var other = manifests[0].Listing with { Digest = new string('A', 64) };
        manifests[0] = manifests[0] with { Listing = other };

        var text = string.Join('\n', Gate(manifests));

        GateAssert.Names(text, "Integration: the shards did not see the same test listing");
    }

    [Fact]
    public void ALegThatSelectedASubsetAndRanOnlyThatSubsetIsAProblemOfItsProject()
    {
        var manifests = ShardGateFixture.Allocations;
        var listing = ShardGateFixture.AllocationListing;
        var spec = manifests[0].Shard;
        var subset = listing.Where(c => spec.Owns(c.DisplayName)).Skip(1).ToList();
        var identity = ShardGateFixture.Identity("Allocation");
        manifests[0] = ShardManifest.Of(identity, spec, listing, subset, ShardManifests.Clean(subset.Count));

        var text = string.Join('\n', Gate(manifests));

        GateAssert.Names(text, "Allocation: the shards ran");
        GateAssert.Names(text, "Allocation: the names the shards selected do not add up to the names listed");
    }

    [Fact]
    public void ALegThatSelectedTheRightNumberOfWrongNamesIsCaughtByTheNameDigestAlone()
    {
        var manifests = ShardGateFixture.Both();
        var at = manifests.FindIndex(m => m.Identity.Project == "Integration" && m.Index == 3);
        var wrong = manifests[at].Selection with { Names = NameDigest.Of(["a name the listing does not hold"]) };
        manifests[at] = manifests[at] with { Selection = wrong };

        var problem = Assert.Single(Gate(manifests));

        GateAssert.Names(problem, "Integration: the names the shards selected do not add up to the names listed");
    }

    [Fact]
    public void ALegThatRanFewerCasesThanItSelectedAndOneThatRanMoreAreBothProblems()
    {
        var manifests = ShardGateFixture.Integrations;
        manifests[0] = manifests[0] with { Totals = ShardManifests.Clean(manifests[0].Selected - 1) };
        manifests[1] = manifests[1] with { Totals = ShardManifests.Clean(manifests[1].Selected + 1) };

        var text = string.Join('\n', Gate(manifests));

        GateAssert.Names(text, $"Integration: shard 0 selected {manifests[0].Selected} test cases and ran");
        GateAssert.Names(text, $"Integration: shard 1 selected {manifests[1].Selected} test cases and ran");
    }

    [Fact]
    public void AManifestOfAProjectThatIsNotExpectedIsAProblemEvenWhenBothExpectedProjectsAreComplete()
    {
        var manifests = ShardGateFixture.Both();
        manifests.Add(manifests[0] with { Identity = ShardGateFixture.Identity("Elsewhere") });

        var problem = Assert.Single(Gate(manifests));

        GateAssert.Names(problem, "a manifest of project Elsewhere shard 0 is not of an expected project");
    }

    [Fact]
    public void AnIntegrationManifestUnderTheAllocationIdentityLeavesBothProjectsRed()
    {
        var manifests = ShardGateFixture.Both();
        var at = manifests.FindIndex(m => m.Identity.Project == "Integration" && m.Index == 0);
        manifests[at] = manifests[at] with { Identity = ShardGateFixture.Identity("Allocation") };

        var text = string.Join('\n', Gate(manifests));

        GateAssert.Names(text, "Integration: shard 0 of 4 is missing");
        GateAssert.Names(text, "Allocation: the shards do not agree on one shard count");
    }

    [Fact]
    public void AManifestOfAnotherChannelIsNamedAndDoesNotCountAsALegOfThisOne()
    {
        var manifests = ShardGateFixture.Both();
        var at = manifests.FindIndex(m => m.Identity.Project == "Allocation" && m.Index == 0);
        manifests[at] = manifests[at] with { Identity = ShardGateFixture.Identity("Allocation", "11.0.x") };

        var text = string.Join('\n', Gate(manifests));

        GateAssert.Names(text, "a manifest of project Allocation shard 0 is of channel 11.0.x, ");
        GateAssert.Names(text, "this gate is of channel 10.0.x");
        GateAssert.Names(text, "Allocation: shard 0 of 2 is missing");
    }

    [Fact]
    public void AGateOfAnotherChannelRefusesEveryManifestOfThisOne()
    {
        var problems = ShardGate.Problems("11.0.x", ShardGateFixture.Projects, ShardGateFixture.Both());

        var text = string.Join('\n', problems);
        GateAssert.Names(text, "Allocation: no shard manifest was found");
        GateAssert.Names(text, "Integration: no shard manifest was found");
    }

    [Fact]
    public void TheNameOfAProjectIsNeverTakenFromTheManifestRaw()
    {
        var manifests = ShardGateFixture.Integrations;
        manifests.Add(manifests[0] with { Identity = ShardGateFixture.Identity("Evil\n::error::x") });

        var text = string.Join('\n', ShardGate.Problems(ShardGateFixture.Channel, ["Integration"], manifests));

        Assert.DoesNotContain("\n::", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSummaryHoldsTheListedAndRunCasesAndTheLegsOfEachProject()
    {
        var manifests = ShardGateFixture.Both();
        var integration = manifests.Where(m => m.Identity.Project == "Integration").ToList();
        var allocation = manifests.Where(m => m.Identity.Project == "Allocation").ToList();

        var text = ShardGateSummary.Text(ShardGateFixture.Channel, ShardGateFixture.Projects, manifests);

        GateAssert.Names(text, $"- Integration: test cases listed {integration[0].Listed}, ");
        GateAssert.Names(text, $"test cases run {integration.Sum(m => m.Totals.Total)}, legs {integration.Count}");
        GateAssert.Names(text, $"- Allocation: test cases listed {allocation[0].Listed}, ");
        GateAssert.Names(text, $"test cases run {allocation.Sum(m => m.Totals.Total)}, legs {allocation.Count}");
    }
}
