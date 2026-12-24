using Xunit;

namespace LinqLite.Integration.Tests;

// Unoptimised code, optimised code in its first calls under default tiering, and tiered compilation off.
public sealed class DirectSiteThrowComparisonTests
{
    [Theory]
    [InlineData(true, "-p:Configuration=Debug")]
    [InlineData(true, "-p:Configuration=Release")]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfADirectSiteCostsMoreThanTheSameSystemLinqCall(
        bool unoptimised,
        params string[] properties) =>
        ThrowComparison.Holds([.. DirectSiteShape.All().Select(shape => shape.Row(unoptimised))], properties);
}
