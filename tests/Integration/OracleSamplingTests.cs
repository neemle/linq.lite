using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleSamplingTests
{
    private static readonly ChainFamily[] Sampled =
        [ChainFamily.Length3, ChainFamily.Length4, ChainFamily.Length5, ChainFamily.Typed, ChainFamily.Cycle];

    private static string Stratum(int number) => number < 2 ? "small" : number < 50 ? "mid" : "big";

    private static IEnumerable<int> Of(IReadOnlyList<int> picked, string stratum) =>
        picked.Where(number => Stratum(number) == stratum);

    private static IEnumerable<string> Labels(FamilySelection selection, RootKind root) => selection.Shapes
        .Where(shape => shape.Root == root)
        .Select(shape => shape.Label)
        .Order();

    [Fact]
    public void AStratifiedPickGivesEveryStratumItsShareAndHandsWhatASmallStratumCannotUseToTheOthers()
    {
        var items = Enumerable.Range(0, 100).ToList();

        var picked = Sampling.Stratified(items, Stratum, 12, Sampling.Seed);

        Assert.Equal(12, picked.Count);
        Assert.Equal([0, 1], Of(picked, "small"));
        Assert.Equal(5, Of(picked, "mid").Count());
        Assert.Equal(5, Of(picked, "big").Count());
        Assert.Equal(picked.Order().ToList(), picked);
    }

    [Fact]
    public void AStratifiedPickWithAsManyPicksAsStrataTakesOneFromEach()
    {
        var items = Enumerable.Range(0, 100).ToList();

        var picked = Sampling.Stratified(items, Stratum, 3, Sampling.Seed);

        Assert.Equal(3, picked.Count);
        Assert.All(new[] { "small", "mid", "big" }, stratum => Assert.Single(Of(picked, stratum)));
    }

    [Fact]
    public void AStratifiedPickWithFewerPicksThanStrataFailsInsteadOfLeavingAStratumEmpty()
    {
        var items = Enumerable.Range(0, 100).ToList();

        var failure = Assert.Throws<SamplingException>(
            () => Sampling.Stratified(items, number => (number % 5).ToString(), 3, Sampling.Seed));

        Assert.Contains("cap of 3", failure.Message, StringComparison.Ordinal);
        Assert.Contains("5 strata", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AStratifiedPickIsRepeatableKeepsEverythingUnderTheCapAndChangesWithTheSeed()
    {
        var items = Enumerable.Range(0, 100).ToList();
        var picked = Sampling.Stratified(items, Stratum, 12, Sampling.Seed);

        Assert.Equal(items, Sampling.Stratified(items, Stratum, 100, Sampling.Seed));
        Assert.Equal(picked, Sampling.Stratified(items, Stratum, 12, Sampling.Seed));
        Assert.NotEqual(picked, Sampling.Stratified(items, Stratum, 12, Sampling.Seed + 1));
    }

    [Fact]
    public void EveryStratumDrawsWithItsOwnSeedDerivedFromTheNamedSeedAndTheStratumKey()
    {
        var items = Enumerable.Range(0, 100).ToList();

        var picked = Sampling.Stratified(items, number => number < 50 ? "first" : "second", 20, Sampling.Seed);

        var first = picked.Where(number => number < 50);
        var second = picked.Where(number => number >= 50).Select(number => number - 50);
        Assert.NotEqual(first, second);
        var array = Sampling.StratumSeed(Sampling.Seed, "Array/accepted");
        Assert.Equal(array, Sampling.StratumSeed(Sampling.Seed, "Array/accepted"));
        Assert.NotEqual(array, Sampling.StratumSeed(Sampling.Seed, "List/accepted"));
        Assert.NotEqual(array, Sampling.StratumSeed(Sampling.Seed + 1, "Array/accepted"));
    }

    [Fact]
    public void TheArrayAndTheListHalfOfASampledFamilyAreNotTheSameShapes()
    {
        var families = FamilySelections.All(ChainWalk.TableShapes());

        foreach (var family in new[] { ChainFamily.Length5, ChainFamily.Typed, ChainFamily.Cycle })
        {
            var selection = families.Single(other => other.Family == family);
            if (selection.Mode == "sample")
            {
                Assert.NotEqual(Labels(selection, RootKind.Array), Labels(selection, RootKind.List));
            }
        }
    }

    [Fact]
    public void EverySampledFamilyHoldsAShapeOfEveryStratumAndItsCapIsAtLeastTwiceItsStrata()
    {
        var families = FamilySelections.All(ChainWalk.TableShapes()).Where(other => Sampled.Contains(other.Family));
        foreach (var selection in families)
        {
            var held = selection.Shapes.Select(Strata.For(selection.Family)).Distinct().Count();
            var name = selection.Family + " cap " + selection.Cap + " over " + selection.Strata + " strata";

            Assert.True(held == selection.Strata, name + " holds " + held);
            Assert.True(selection.Cap >= 2 * selection.Strata, name + " is below twice the strata");
        }
    }

    [Fact]
    public void ACapBelowTheStrataOfAFamilyFailsTheGeneratorAndNamesTheFamilyTheCapAndTheStrata()
    {
        var failure = Assert.Throws<SamplingException>(() => OracleSet.Of(23, []));

        Assert.Contains("Typed", failure.Message, StringComparison.Ordinal);
        Assert.Contains("cap of 23", failure.Message, StringComparison.Ordinal);
        Assert.Contains("24 strata", failure.Message, StringComparison.Ordinal);
        Assert.Contains("raise FamilyCaps.Typed", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheLengthFamiliesKeepAnInterceptedChainOverEachRoot()
    {
        var families = FamilySelections.All(ChainWalk.TableShapes());

        foreach (var family in new[] { ChainFamily.Length3, ChainFamily.Length4, ChainFamily.Length5 })
        {
            var shapes = families.Single(selection => selection.Family == family).Shapes;
            foreach (var root in Enum.GetValues<RootKind>())
            {
                Assert.Contains(shapes, shape => shape.Root == root && shape.Accepted);
            }
        }
    }

    [Fact]
    public void TheTypedSampleHoldsACountASizedAndABufferedChainOverEveryRootAndElementType()
    {
        var typed = FamilySelections.All(ChainWalk.TableShapes()).Single(other => other.Family == ChainFamily.Typed);

        Assert.Equal(2 * Domain.Others.Count * 3, typed.Strata);
        Assert.True(typed.Cap >= 2 * typed.Strata);
        foreach (var root in Enum.GetValues<RootKind>())
        {
            foreach (var domain in Domain.Others)
            {
                foreach (var kind in new[] { "Count", "sized", "buffered" })
                {
                    Assert.Contains(
                        typed.Shapes,
                        shape => shape.Root == root && shape.At(0) == domain && Strata.PathKind(shape) == kind);
                }
            }
        }
    }
}
