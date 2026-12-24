using Xunit;

namespace LinqLite.Integration.Tests;

// A selector that throws inside ToArray or ToList of a select or of its window: unoptimised, tiered, tiering off.
public sealed class SelectFillThrowComparisonTests
{
    [Theory]
    [InlineData(true, "-p:Configuration=Debug")]
    [InlineData(true, "-p:Configuration=Release")]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfASelectorInAFillCostsMoreThanTheSameSystemLinqCall(
        bool unoptimised,
        params string[] properties) =>
        ThrowComparison.Holds([.. SelectFillShape.All().Select(shape => shape.Row(unoptimised))], properties);
}
