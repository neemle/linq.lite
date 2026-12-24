using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SkipTreeGrowthTests
{
    private const int Longest = 6;

    private static readonly OperatorKind[] Links =
        [OperatorKind.Where, OperatorKind.Select, OperatorKind.Skip, OperatorKind.Take, OperatorKind.WhereIndexed];

    private static readonly OperatorKind[] WithTake =
        [OperatorKind.Take, OperatorKind.Where, OperatorKind.Select, OperatorKind.Skip];

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void TheLinkPastTheBoundIsTheOneTheWholeTreeNames(RootKind root)
    {
        var chains = new List<OperatorKind[]> { Array.Empty<OperatorKind>() };
        for (var length = 1; length <= Longest; length++)
        {
            chains = [.. chains.SelectMany(chain => Links.Select(link => (OperatorKind[])[.. chain, link]))
                .Where(chain => UnitTable.Walk(root, chain, TerminalKind.Sum).Accepted)];
            Assert.All(chains, chain => Assert.Equal(
                SkipTree.Of(root, chain).FirstLinkPast(UnitTable.DeadSkipBound),
                SkipTree.FirstLinkPast(root, chain, UnitTable.DeadSkipBound)));
        }
    }

    [Fact]
    public void TheWholeTreeOfARepeatedWhereSelectSkipDoublesWithEveryRepeat()
    {
        var sizes = Enumerable.Range(3, 6).Select(repeats => Size(Repeated(repeats))).ToArray();
        var text = string.Join(" ", sizes);

        Assert.All(sizes.Zip(sizes.Skip(1)), pair => Assert.True(pair.Second >= 1.9 * pair.First, text));
    }

    [Fact]
    public void ATakeAfterEverySkipKeepsTheWholeTreeAsSmallAsThatOfOneRepeat()
    {
        var sizes = Enumerable.Range(1, 50)
            .Select(repeats => Size([.. Enumerable.Repeat(WithTake, repeats).SelectMany(links => links)]));

        Assert.All(sizes, size => Assert.Equal(3, size));
    }

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void ALongRepeatIsRefusedAtTheLinkOfTheShortOne(RootKind root)
    {
        var expected = SkipTree.Of(root, Repeated(4)).FirstLinkPast(UnitTable.DeadSkipBound);

        Assert.NotNull(expected);
        Assert.Equal(expected, SkipTree.FirstLinkPast(root, Repeated(100), UnitTable.DeadSkipBound));
        Assert.Equal(expected, UnitTable.Fold(root, Repeated(100), TerminalKind.Sum).FailingLink);
    }

    private static OperatorKind[] Repeated(int repeats) =>
        [.. Enumerable.Repeat(WithTake[1..], repeats).SelectMany(links => links)];

    private static int Size(OperatorKind[] chain)
    {
        var seen = new HashSet<SkipTree>(ReferenceEqualityComparer.Instance);
        var pending = new Stack<SkipTree>([SkipTree.Of(RootKind.Array, chain)]);
        while (pending.TryPop(out var tree))
        {
            if (seen.Add(tree) && tree.Splits)
            {
                pending.Push(tree.Dead!);
                pending.Push(tree.Live!);
            }
        }

        return seen.Count;
    }
}
