using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class LegSplitTests
{
    private readonly IReadOnlyList<string> names = InstrManifests.RealNames();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(7)]
    public void TheLegsTakeTheNamesInTurnInTheOrderOfExpectedTxt(int count)
    {
        var legs = Split(count);

        for (var position = 0; position < names.Count; position++)
        {
            Assert.Equal(names[position], legs[position % count][position / count]);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(7)]
    public void EveryNameIsInExactlyOneLegAndTheLegSizesDifferByAtMostOne(int count)
    {
        var legs = Split(count);

        var selected = legs.SelectMany(leg => leg).ToList();
        Assert.Equal(names.Order(StringComparer.Ordinal), selected.Order(StringComparer.Ordinal));
        Assert.InRange(legs.Max(leg => leg.Count) - legs.Min(leg => leg.Count), 0, 1);
    }

    [Fact]
    public void ACountAboveTheNumberOfNamesLeavesTheLastLegEmpty()
    {
        var last = new ShardSpec(names.Count, names.Count + 1);

        Assert.Empty(LegSplit.Names(names, last));
    }

    [Fact]
    public void TheGateReportsNamesSwappedBetweenTwoLegs()
    {
        var legs = InstrManifests.Legs(names, 6);
        var first = legs[0].Names.ToList();
        var second = legs[1].Names.ToList();
        (first[0], second[0]) = (second[0], first[0]);
        legs[0] = Selecting(legs[0], first);
        legs[1] = Selecting(legs[1], second);

        var problems = GateChecks.Problems(names, legs);

        Assert.Contains("leg 0 selected names that differ from the names the rule assigns to it", problems);
        Assert.Contains("leg 1 selected names that differ from the names the rule assigns to it", problems);
    }

    [Fact]
    public void TheGateReportsNamesSwappedInsideOneLeg()
    {
        var legs = InstrManifests.Legs(names, 6);
        var swapped = legs[2].Names.ToList();
        (swapped[0], swapped[1]) = (swapped[1], swapped[0]);
        legs[2] = Selecting(legs[2], swapped);

        var problems = GateChecks.Problems(names, legs);

        Assert.Equal(["leg 2 selected names that differ from the names the rule assigns to it"], problems);
    }

    private static LegManifest Selecting(LegManifest leg, IReadOnlyList<string> selected)
    {
        return leg with { Names = selected, Scenarios = selected.Select(n => InstrManifests.Row(n)).ToList() };
    }

    private List<IReadOnlyList<string>> Split(int count)
    {
        return Enumerable.Range(0, count).Select(i => LegSplit.Names(names, new ShardSpec(i, count))).ToList();
    }
}
