using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ParallelLanesTests
{
    [Fact]
    public void TheRunnerListsEveryBatchOfTheReleaseInvariantOnce() =>
        HoldsEach(typeof(ReleaseInvariantTests), ReleaseShapes.Batches().Count());

    [Fact]
    public void TheRunnerListsEveryPartOfTheCollectionRootsOnce() =>
        HoldsEach(typeof(CollectionRootLinkTests), CollectionRootLinkTests.All().Count());

    private static void HoldsEach(Type owner, int count)
    {
        var listed = OwnListing.Cases.Select(test => test.DisplayName)
            .Where(name => name.StartsWith(owner.FullName + "+", StringComparison.Ordinal))
            .ToList();
        var classes = listed.Select(name => name[..name.IndexOf('(', StringComparison.Ordinal)]).Distinct();
        var arguments = listed.Select(name => name[name.IndexOf('(', StringComparison.Ordinal)..]).Distinct();

        Assert.Equal(ParallelLanes.Count, classes.Count());
        Assert.Equal(count, listed.Count);
        Assert.Equal(count, arguments.Count());
    }
}
