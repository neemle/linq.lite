using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StackCompareTests
{
    [Theory]
    [InlineData(200, 100, 200, 100, false)]
    [InlineData(200, 100, 100, 200, false)]
    [InlineData(200, 100, 201, 100, true)]
    [InlineData(200, 100, 200, 99, true)]
    public void ARowIsWorseWithMoreBytesOrLessDepthThanSystemLinq(
        long offGap,
        int offDepth,
        long onGap,
        int onDepth,
        bool worse)
    {
        Assert.Equal(worse, Row(offGap, offDepth, onGap, onDepth).IsWorse);
    }

    [Theory]
    [InlineData(200, 0)]
    [InlineData(208, 1)]
    public void TheStageFailsOnlyWhenARowTakesMoreStack(long onGap, int exit)
    {
        using var output = new StringWriter();

        var code = StackCompareCommand.Publish("x64", [Row(200, 9, onGap, 9)], new ToolContext(output, _ => null));

        Assert.Equal(exit, code);
        var worse = "**Rows that take more stack with the generator on: " + exit + " of 1**";
        Assert.Contains(worse, output.ToString(), StringComparison.Ordinal);
        var error = output.ToString().Contains("::error title=Stack x64::1 rows", StringComparison.Ordinal);
        Assert.Equal(exit == 1, error);
        Assert.Contains("| first tier | a-row | 200 | " + onGap + " | ", output.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ASampleHoldsTheBytesTheDepthAndTheAnswer()
    {
        Assert.Equal(new StackSample(304, 17, "3"), StackSample.Parse("a-row", "a-row 304 17 3\n"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("other 304 17 3")]
    [InlineData("a-row 304 17")]
    [InlineData("a-row 0 17 3")]
    [InlineData("a-row -8 17 3")]
    [InlineData("a-row 304 0 3")]
    public void AnAnswerThatIsNoSampleOfTheRowFails(string output)
    {
        var failure = Assert.Throws<ToolFailure>(() => StackSample.Parse("a-row", output));

        Assert.StartsWith("a-row: no stack sample", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void RowsWithDifferentAnswersFail()
    {
        Assert.Throws<ToolFailure>(
            () => StackRow.Of("untiered", "a-row", new StackSample(8, 8, "1"), new StackSample(8, 8, "2")));
    }

    [Fact]
    public void TheNamesAreReadWhenOffRunsSystemLinqAndOnRunsGeneratedCode()
    {
        Assert.Equal(["a", "b"], StackPaths.Names("a linq\nb linq\n", "a generated\nb generated\n"));
    }

    [Theory]
    [InlineData("a linq\n", "a linq\n")]
    [InlineData("a generated\n", "a generated\n")]
    [InlineData("a linq\n", "b generated\n")]
    [InlineData("", "")]
    public void ARowThatRunsTheWrongCodeOrIsMissingFails(string off, string on)
    {
        Assert.Throws<ToolFailure>(() => StackPaths.Names(off, on));
    }

    [Fact]
    public void AnAssemblyIsReadInThreeTiersAndANativeBinaryOnce()
    {
        Assert.Equal(["first tier", "after warm-up", "untiered"], StackState.Of("/x/Stack.dll").Select(s => s.Name));
        Assert.Equal(["dotnet", "/x/Stack.dll"], StackState.Command("/x/Stack.dll"));
        Assert.Equal(["NativeAOT"], StackState.Of("/x/Stack").Select(s => s.Name));
        Assert.Equal(["/x/Stack"], StackState.Command("/x/Stack"));
    }

    private static StackRow Row(long offGap, int offDepth, long onGap, int onDepth) => StackRow.Of(
        "first tier",
        "a-row",
        new StackSample(offGap, offDepth, "1"),
        new StackSample(onGap, onDepth, "1"));
}
