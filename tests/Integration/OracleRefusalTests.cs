using System.Globalization;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRefusalTests
{
    private static readonly OracleProgram Program = OracleProgram.Build();

    private static int Count(string line) => int.Parse(line.Split(' ')[^1], CultureInfo.InvariantCulture);

    private static IEnumerable<ChainSpec> Chains(ChainFamily family) =>
        OracleSet.Default.Chains().Where(chain => chain.Family == family);

    private static List<Shape> Shapes(ChainFamily family) =>
        [.. Chains(family).Select(chain => chain.Shape).DistinctBy(shape => shape.Key)];

    private static string Before(Shape shape) => string.Join('.', shape.Links.Take(shape.Outside!.At + 1));

    private static string After(Shape shape) => string.Join('.', shape.Links.Skip(shape.Outside!.At + 1));

    [Fact]
    public void TheDistinctAndToArrayFamiliesAreFixedSetsOfRefusedChainsOverBothRoots()
    {
        foreach (var family in new[] { ChainFamily.Distinct, ChainFamily.ToArray })
        {
            var shapes = Shapes(family).Count;

            Assert.Contains("mode: " + family + " all " + shapes + " of " + shapes + " (fixed set)", Program.Modes);
            Assert.All(Chains(family), chain => Assert.False(chain.Accepted));
            var roots = Chains(family).Select(chain => chain.Root).Distinct().Order();
            Assert.Equal(Enum.GetValues<RootKind>().Order(), roots);
        }
    }

    [Theory]
    [InlineData("Distinct")]
    [InlineData("Where.Distinct")]
    [InlineData("Select.Distinct")]
    [InlineData("Where.Select.Distinct")]
    public void ADistinctLinkIsExpectedRefusedAtTheDistinctLinkWithTheTableReason(string chain)
    {
        var shapes = Shapes(ChainFamily.Distinct).Count(shape => Before(shape) == chain);

        Assert.NotEqual(0, shapes);
        Assert.Contains("LinkOutsideUnitTable " + chain + " Distinct " + shapes, Program.Refusals);
    }

    [Theory]
    [InlineData("Count")]
    [InlineData("ToList")]
    [InlineData("Select.Sum")]
    public void TheRestOfAChainAfterADistinctLinkIsAnotherReportEntryOverAnEnumerableRoot(string rest)
    {
        var shapes = Shapes(ChainFamily.Distinct).Count(shape => After(shape) == rest);
        var sites = Chains(ChainFamily.Distinct).First(chain => chain.Shape.Operators.Count == 2).Sites.ToList();

        Assert.NotEqual(0, shapes);
        Assert.Contains("RootTypeNotSupported " + rest + " - " + shapes, Program.Refusals);
        Assert.Equal(
            [(RefusalReason.LinkOutsideUnitTable, "Distinct"), (RefusalReason.RootTypeNotSupported, string.Empty)],
            sites.Select(site => (site.Refusal!.Value, site.Link)));
    }

    [Theory]
    [InlineData("Where.ToArray")]
    [InlineData("Select.ToArray")]
    [InlineData("Where.Select.ToArray")]
    [InlineData("Select.Select.ToArray")]
    public void AToArrayTerminalIsExpectedRefusedAtTheTerminalOverBothRoots(string chain)
    {
        var shapes = Shapes(ChainFamily.ToArray).Count(shape => string.Join('.', shape.Links) == chain);

        Assert.NotEqual(0, shapes);
        Assert.Contains("LinkOutsideUnitTable " + chain + " ToArray " + shapes, Program.Refusals);
    }

    [Fact]
    public void TheChainsWriteTheDistinctCallBeforeTheirTerminalAndTheToArrayCallInsteadOfIt()
    {
        var source = Program.Source;

        Assert.Contains(".Distinct().Count()", source, StringComparison.Ordinal);
        Assert.Contains(".Distinct().Select(", source, StringComparison.Ordinal);
        Assert.Contains(".Select(", source, StringComparison.Ordinal);
        Assert.Contains("ToArray.Array.Where.Select.ToArray.n5", source, StringComparison.Ordinal);
        Assert.Contains("Distinct.List.Select.Distinct.ToList.n5", source, StringComparison.Ordinal);
        Assert.Contains("Distinct.Array.int-string.Select.Distinct.ToList.n5", source, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRefusalLinesStillAddUpToTheRefusedChainsOfTheProgram()
    {
        Assert.Equal(Program.Refused, Program.Refusals.Sum(Count));
        Assert.Equal(Program.Chains, Program.Intercepted + Program.Refused);
    }
}
