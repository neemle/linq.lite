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

    [Theory]
    [InlineData(true, "-p:Configuration=Debug")]
    [InlineData(true, "-p:Configuration=Release")]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfADirectSiteWithAnotherLinkCostsMoreThanTheSameSystemLinqCall(
        bool unoptimised,
        params string[] properties) =>
        ThrowComparison.Holds([.. DirectSiteShape.Added().Select(shape => shape.Row(unoptimised))], properties);

    [Theory]
    [InlineData(true, "-p:Configuration=Debug")]
    [InlineData(true, "-p:Configuration=Release")]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOverConcatWithOneSideEmptyCostsMoreThanTheSameSystemLinqCall(
        bool unoptimised,
        params string[] properties) =>
        ThrowComparison.Holds([.. DirectSiteShape.OneSided().Select(shape => shape.Row(unoptimised))], properties);

    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfAReducingTerminalOverConcatWithOneSideEmptyCostsMoreThanTheSameSystemLinqCall(
        params string[] properties) =>
        ThrowComparison.Holds([.. ReducingSiteShape.OneSided().Select(shape => shape.Row())], properties);

    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfAReducingTerminalCostsMoreThanTheSameSystemLinqCall(
        params string[] properties) =>
        ThrowComparison.Holds([.. ReducingSiteShape.Whole().Select(shape => shape.Row())], properties);

    [Theory]
    [InlineData(true, "-p:Configuration=Debug")]
    [InlineData(false, "-p:Configuration=Release")]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowBehindASelectAtAGenericSiteCostsMoreThanTheSameSystemLinqCall(
        bool unoptimised,
        params string[] properties) =>
        ThrowComparison.Holds(
            [.. DirectSiteShape.BehindSelect().Select(shape => shape.Row(unoptimised))],
            properties);
}
