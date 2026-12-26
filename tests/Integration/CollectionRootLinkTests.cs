using Xunit;

namespace LinqLite.Integration.Tests;

public static class CollectionRootLinkTests
{
    public static IEnumerable<(string Name, int Part)> All() =>
        from root in CollectionCases.All
        from part in Enumerable.Range(0, CollectionPrograms.Parts(root))
        select (root.Name, part);

    public static TheoryData<string, int> Parts(int lane) => [.. ParallelLanes.Of(All(), lane)];

    public sealed class First
    {
        [Theory]
        [MemberData(nameof(Parts), 0, MemberType = typeof(CollectionRootLinkTests))]
        public void EveryLinkSequenceAnswersEveryTerminalAsSystemLinqDoes(string name, int part) =>
            Answers(name, part);
    }

    public sealed class Second
    {
        [Theory]
        [MemberData(nameof(Parts), 1, MemberType = typeof(CollectionRootLinkTests))]
        public void EveryLinkSequenceAnswersEveryTerminalAsSystemLinqDoes(string name, int part) =>
            Answers(name, part);
    }

    public sealed class Third
    {
        [Theory]
        [MemberData(nameof(Parts), 2, MemberType = typeof(CollectionRootLinkTests))]
        public void EveryLinkSequenceAnswersEveryTerminalAsSystemLinqDoes(string name, int part) =>
            Answers(name, part);
    }

    public sealed class Fourth
    {
        [Theory]
        [MemberData(nameof(Parts), 3, MemberType = typeof(CollectionRootLinkTests))]
        public void EveryLinkSequenceAnswersEveryTerminalAsSystemLinqDoes(string name, int part) =>
            Answers(name, part);
    }

    private static void Answers(string name, int part)
    {
        var root = CollectionCases.All.Single(candidate => candidate.Name == name);

        var sites = CollectionPrograms.Part(root, part);

        var result = Parity.Intercepted(CollectionPrograms.Source(root, sites));

        Assert.Null(result.Failure);
        Assert.Equal(
            sites.Sum(site => site.Chain.Length + (root.Opening is null ? 1 : 2)),
            Parity.InterceptorCount(result));
    }
}
