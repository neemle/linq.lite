using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class TakeRangeStateTests
{
    private const int Repeats = 128;

    [Theory]
    [InlineData(RootKind.Array)]
    [InlineData(RootKind.List)]
    public void ARunOfRangesKeepsAtMostThreeStates(RootKind root)
    {
        var chain = Enumerable.Repeat(OperatorKind.TakeRange, Repeats);

        AssertStates(root, chain, _ => 3);
    }

    [Theory]
    [InlineData(RootKind.Array, "WR")]
    [InlineData(RootKind.List, "WR")]
    [InlineData(RootKind.Array, "SRK")]
    [InlineData(RootKind.List, "SRK")]
    [InlineData(RootKind.Array, "KRT")]
    [InlineData(RootKind.List, "KRT")]
    [InlineData(RootKind.Array, "WRST")]
    [InlineData(RootKind.List, "WRST")]
    public void RangesAmongOtherLinksKeepStatesLinearInTheLinks(RootKind root, string pattern)
    {
        var chain = Enumerable.Repeat(pattern, Repeats).SelectMany(letters => letters).Select(Link);

        AssertStates(root, chain, link => 4 * (link + 1));
    }

    // The bound is asked at every link, so a set that grows exponentially fails here long before it fills memory.
    private static void AssertStates(RootKind root, IEnumerable<OperatorKind> chain, Func<int, int> bound)
    {
        List<UnitState> states = [UnitTable.Start(root)];
        var link = 0;
        foreach (var op in chain)
        {
            var next = UnitTable.After(states, op);

            Assert.DoesNotContain(null, next);
            Assert.True(next.Count <= bound(link), "link " + link + ": " + next.Count + " states");
            states = [.. next.OfType<UnitState>()];
            link++;
        }
    }

    private static OperatorKind Link(char letter) => letter switch
    {
        'W' => OperatorKind.Where,
        'S' => OperatorKind.Select,
        'R' => OperatorKind.TakeRange,
        'K' => OperatorKind.Skip,
        'T' => OperatorKind.Take,
        _ => throw new ArgumentOutOfRangeException(nameof(letter)),
    };
}
