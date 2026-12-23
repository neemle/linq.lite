using Xunit;

namespace LinqLite.Integration.Tests;

// Unoptimised code, optimised code in its first calls under default tiering, and tiered compilation off.
public sealed class DirectSiteThrowComparisonTests
{
    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfADirectSiteCostsMoreThanTheSameSystemLinqCall(params string[] properties) =>
        ThrowComparison.Holds([.. DirectSiteShape.All().Select(shape => shape.Row())], properties);
}
