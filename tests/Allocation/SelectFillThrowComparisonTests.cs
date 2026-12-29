using Xunit;

namespace LinqLite.Integration.Tests;

// A selector that throws inside ToArray or ToList of a select or of its window: unoptimised, tiered, tiering off.
public sealed class SelectFillThrowComparisonTests
{
    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfASelectorInAFillCostsMoreThanTheSameSystemLinqCall(params string[] properties) =>
        ThrowComparison.Holds([.. SelectFillShape.All().Select(shape => shape.Row())], properties);
}
