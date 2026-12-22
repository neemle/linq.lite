using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReleaseWalkerTests
{
    [Theory]
    [InlineData(false, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(false, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    [InlineData(true, "-p:Configuration=Release", "-p:TieredCompilation=false")]
    [InlineData(true, "-p:Configuration=Debug", "-p:TieredCompilation=true")]
    public void AfterEveryCallEveryObjectOfTheChainHoldsNoDelegateAndNoSourceAndTheRootIsInItsSlot(
        bool generic,
        params string[] properties)
    {
        var shapes = generic ? ObjectBytesProgram.GenericShapes() : ObjectBytesProgram.ClosedShapes();
        shapes = [.. shapes.Where(shape => shape.Length <= 10)];

        var result = AllocationConsumer.Run(ReleaseWalkerProgram.Source(shapes, generic), properties);

        Assert.True(result.ExitCode == 0, result.BuildLog + result.Output);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        var failed = lines.Where(line => line.StartsWith('~')).Take(40);
        Assert.True(!failed.Any(), string.Join(Environment.NewLine, failed));
        Assert.Equal(shapes.Count, lines.Count(line => line.StartsWith("ok ", StringComparison.Ordinal)));
    }
}
