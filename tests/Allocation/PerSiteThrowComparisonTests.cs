using Xunit;

namespace LinqLite.Integration.Tests;

// Unoptimised code, optimised code in its first calls under default tiering, and tiered compilation off.
public sealed class PerSiteThrowComparisonTests
{
    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfATerminalBehindASelectAtAGenericSiteCostsMoreThanTheSameSystemLinqCall(
        params string[] properties) =>
        ThrowComparison.Holds([.. PerSiteThrowShape.All().Select(shape => shape.Row)], properties);
}
