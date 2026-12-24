using System.Globalization;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRefusalTests
{
    private static readonly OracleProgram Program = DefaultOracle.Program;

    private static int Count(string line) => int.Parse(line.Split(' ')[^1], CultureInfo.InvariantCulture);

    private static IEnumerable<ChainSpec> Chains(ChainFamily family) =>
        OracleSet.Default.Chains().Where(chain => chain.Family == family);

    private static List<Shape> Shapes(ChainFamily family) =>
        [.. Chains(family).Select(chain => chain.Shape).DistinctBy(shape => shape.Key)];

    private static string Before(Shape shape) => string.Join('.', shape.Links.Take(shape.Outside!.At + 1));

    private static string After(Shape shape) => string.Join('.', shape.Links.Skip(shape.Outside!.At + 1));

    [Fact]
    public void TheDistinctFamilyIsAFixedSetOfRefusedChainsOverBothRoots()
    {
        foreach (var family in new[] { ChainFamily.Distinct })
        {
            var shapes = Shapes(family).Count;

            Assert.Contains("mode: " + family + " all " + shapes + " of " + shapes + " (fixed set)", Program.Modes);
            Assert.All(Chains(family), chain => Assert.False(chain.Accepted));
            var roots = Chains(family).Select(chain => chain.Root).Distinct().Order();
            Assert.Equal(CorpusRoots.All.Order(), roots);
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

    [Fact]
    public void TheChainsWriteTheDistinctCallBeforeTheirTerminal()
    {
        var source = Program.Source;

        Assert.Contains(source, chunk => chunk.Contains(".Distinct().Count()", StringComparison.Ordinal));
        Assert.Contains(source, chunk => chunk.Contains(".Distinct().Select(", StringComparison.Ordinal));
        Assert.Contains(source, chunk => chunk.Contains(".Select(", StringComparison.Ordinal));
        var ids = OracleRowIds.In(source).ToHashSet();
        Assert.Contains("Distinct.List.Select.Distinct.ToList.n5", ids);
        Assert.Contains("Distinct.Array.int-string.Select.Distinct.ToList.n5", ids);
    }

    [Fact]
    public void TheRefusalLinesStillAddUpToTheRefusedChainsOfTheProgram()
    {
        Assert.Equal(Program.Refused, Program.Refusals.Sum(Count));
        Assert.Equal(Program.Chains, Program.Intercepted + Program.Refused);
    }
}
