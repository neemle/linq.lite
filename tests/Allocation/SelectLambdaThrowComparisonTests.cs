// The terminals and links behind a Select that the direct site and raising rows leave out (LINQ-355).
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class SelectLambdaThrowComparisonTests
{
    [Theory]
    [InlineData("-p:Configuration=Debug")]
    [InlineData("-p:Configuration=Release")]
    [InlineData("-p:Configuration=Release", "-p:TieredCompilation=false")]
    public void NoThrowOfALambdaBehindASelectAtAGenericSiteCostsMoreThanTheSameSystemLinqCall(
        params string[] properties) =>
        ThrowComparison.Holds([.. SelectLambdaThrowShape.All().Select(shape => shape.Row())], properties);
}
