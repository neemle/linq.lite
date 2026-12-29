using Xunit;

namespace LinqLite.Integration.Tests;

// What a terminal raises on its own costs no more than in System.Linq: unoptimised, tiered and with tiering off.
public sealed class TerminalRaiseComparisonTests
{
    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoRaiseOfATerminalCostsMoreThanTheSameSystemLinqCall(params string[] properties) =>
        ThrowComparison.Holds(
            [.. TerminalRaiseShape.All().Where(shape => shape.Raises).Select(shape => shape.Row())],
            properties);
}
