using System.Globalization;
using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleRefusalTests
{
    private static readonly OracleProgram Program = OracleProgram.Build();

    private static int PerShape => Enum.GetValues<RootKind>().Length;

    private static int Count(string line) => int.Parse(line.Split(' ')[^1], CultureInfo.InvariantCulture);

    private static IEnumerable<ChainSpec> Chains(ChainFamily family) =>
        OracleSet.Default.Chains().Where(chain => chain.Family == family);

    [Fact]
    public void TheDistinctAndToArrayFamiliesAreFixedSetsOfRefusedChainsOverBothRoots()
    {
        Assert.Contains("mode: Distinct all 28 of 28 (fixed set)", Program.Modes);
        Assert.Contains("mode: ToArray all 8 of 8 (fixed set)", Program.Modes);
        foreach (var family in new[] { ChainFamily.Distinct, ChainFamily.ToArray })
        {
            Assert.All(Chains(family), chain => Assert.False(chain.Accepted));
            var roots = Chains(family).Select(chain => chain.Root).Distinct().Order();
            Assert.Equal(Enum.GetValues<RootKind>().Order(), roots);
        }
    }

    [Theory]
    [InlineData("Distinct", 3)]
    [InlineData("Where.Distinct", 3)]
    [InlineData("Select.Distinct", 5)]
    [InlineData("Where.Select.Distinct", 3)]
    public void ADistinctLinkIsExpectedRefusedAtTheDistinctLinkWithTheTableReason(string chain, int shapes)
    {
        Assert.Contains("LinkOutsideUnitTable " + chain + " Distinct " + (shapes * PerShape), Program.Refusals);
    }

    [Fact]
    public void TheRestOfAChainAfterADistinctLinkIsAnotherReportEntryOverAnEnumerableRoot()
    {
        Assert.Contains("RootTypeNotSupported Count - " + (5 * PerShape), Program.Refusals);
        Assert.Contains("RootTypeNotSupported ToList - " + (5 * PerShape), Program.Refusals);
        Assert.Contains("RootTypeNotSupported Select.Sum - " + (4 * PerShape), Program.Refusals);
        var sites = Chains(ChainFamily.Distinct).First(chain => chain.Shape.Operators.Count == 2).Sites.ToList();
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
        Assert.Contains("LinkOutsideUnitTable " + chain + " ToArray " + PerShape, Program.Refusals);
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
