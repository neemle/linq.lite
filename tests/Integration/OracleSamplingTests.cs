using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleSamplingTests
{
    private static string Stratum(int number) => number < 2 ? "small" : number < 50 ? "mid" : "big";

    private static IEnumerable<int> Of(IReadOnlyList<int> picked, string stratum) =>
        picked.Where(number => Stratum(number) == stratum);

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
    public void AStratifiedPickIsRepeatableKeepsEverythingUnderTheCapAndChangesWithTheSeed()
    {
        var items = Enumerable.Range(0, 100).ToList();

        var picked = Sampling.Stratified(items, Stratum, 12, Sampling.Seed);

        Assert.Equal(items, Sampling.Stratified(items, Stratum, 100, Sampling.Seed));
        Assert.Equal(picked, Sampling.Stratified(items, Stratum, 12, Sampling.Seed));
        Assert.NotEqual(picked, Sampling.Stratified(items, Stratum, 12, Sampling.Seed + 1));
    }

    [Fact]
    public void TheLengthFamiliesKeepAnInterceptedChainOverEachRootAndTheTypedFamiliesEveryElementTypeOverEachRoot()
    {
        var table = ChainWalk.TableShapes();
        var families = FamilySelections.All(table);

        foreach (var family in new[] { ChainFamily.Length3, ChainFamily.Length4, ChainFamily.Length5 })
        {
            var shapes = families.Single(selection => selection.Family == family).Shapes;
            foreach (var root in Enum.GetValues<LinqLite.Emit.RootKind>())
            {
                Assert.Contains(shapes, shape => shape.Root == root && shape.Accepted);
                Assert.Contains(shapes, shape => shape.Root == root && !shape.Accepted);
            }
        }

        foreach (var family in new[] { ChainFamily.Typed, ChainFamily.Cycle })
        {
            var shapes = families.Single(selection => selection.Family == family).Shapes;
            var domains = shapes.Select(shape => shape.At(0)).Distinct().Count();
            Assert.Equal(family == ChainFamily.Typed ? 4 : 5, domains);
        }
    }
}
