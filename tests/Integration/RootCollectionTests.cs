using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RootCollectionTests
{
    private const string Folded = "Aggregate(0, (sum, x) => sum * 3 + T.F(x))";

    // Sizes on both sides of one and of several vectors of 128, 256 and 512 bits.
    private static readonly int[] Sizes = [0, 1, 2, 3, 4, 5, 7, 8, 9, 15, 16, 17, 31, 32, 33, 1000];

    [Fact]
    public void ABareRangeFillsAnArrayAndAListOfExactlyItsCount() => Parity.Intercepted(RootPrograms.Running(
    [
        .. Sizes.SelectMany(size => Filled("Enumerable.Range(-5, " + size + ")")),
        .. Filled("Enumerable.Range(int.MaxValue - 16, 17)"),
        .. Filled("Enumerable.Range(int.MinValue, 17)"),
    ]));

    [Fact]
    public void ABareRepeatFillsAnArrayWithTheElement() => Parity.Intercepted(RootPrograms.Running(
        "T.Array(Enumerable.Repeat(0, 5).ToArray())",
        "T.Array(Enumerable.Repeat(7, 0).ToArray())",
        "T.Array(Enumerable.Repeat(7, 17).ToArray())",
        "T.Array(Enumerable.Repeat(\"a\", 3).ToArray())",
        "T.Array(Enumerable.Repeat<string?>(null, 3).ToArray())",
        "T.Array(Enumerable.Repeat<int?>(null, 3).ToArray())",
        "T.Array(Enumerable.Repeat(DayOfWeek.Friday, 3).ToArray())",
        "T.Array(Enumerable.Repeat(new[] { 1 }, 2).ToArray())"));

    [Theory]
    [InlineData("Enumerable.Range(3, 0)")]
    [InlineData("Enumerable.Range(3, 1)")]
    [InlineData("Enumerable.Range(-2, 5)")]
    [InlineData("Enumerable.Range(int.MaxValue - 2, 3)")]
    [InlineData("Enumerable.Repeat(3, 0)")]
    [InlineData("Enumerable.Repeat(3, 1)")]
    [InlineData("Enumerable.Repeat(3, 4)")]
    public void EveryStateCollectsFindsItsExtremesAndFoldsAsSystemLinq(string root)
    {
        string[] states =
            ["", ".Select(x => T.F(x))", ".Where(x => T.P(x))", ".Where(x => T.P(x)).Select(x => T.F(x))"];
        Parity.Intercepted(RootPrograms.Running(
        [
            .. from state in states
               let chain = root + state
               from expression in new[]
               {
                   "T.Array(" + chain + ".ToArray())", chain + ".Min()", chain + ".Max()", chain + "." + Folded,
                   chain + ".Aggregate((left, x) => left - T.F(x))",
                   chain + ".Aggregate(1L, (sum, x) => sum + T.F(x), sum => \"of \" + sum)",
                   chain + ".Aggregate((Func<int, int, int>)null!)",
               }
               select expression,
        ]));
    }

    [Fact]
    public void ACheckedConsumerFillsARangeThatEndsAtTheLargestInt()
    {
        var program = RootPrograms.Running(
        [
            .. Filled("Enumerable.Range(int.MaxValue - 16, 17)"),
            .. Filled("Enumerable.Range(int.MaxValue, 1)"),
            "Enumerable.Range(int.MaxValue - 2, 3).Max()",
            "Enumerable.Range(int.MinValue, int.MaxValue).Max()",
        ]);
        var classic = ConsumerBuild.Run(program, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=false");
        var generated = ConsumerBuild.Run(program, "-p:CheckForOverflowUnderflow=true", "-p:LinqLiteEnabled=true");

        Assert.True(classic.ExitCode == 0, classic.BuildLog + classic.Output);
        Assert.True(generated.ExitCode == 0, generated.BuildLog + generated.Output);
        Assert.NotEmpty(generated.GeneratedFiles);
        Assert.Equal(classic.Output, generated.Output);
    }

    private static string[] Filled(string root) =>
        ["T.Array(" + root + ".ToArray())", "T.List(" + root + ".ToList())"];
}
