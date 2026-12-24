using LinqLite.Emit;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class StartupStageTests
{
    private const long Block = 1048;

    [Theory]
    [InlineData("Chains", 1)]
    [InlineData("Chains", 10)]
    [InlineData("Statics", 100)]
    public void AProgramHoldsOneClassForEachSiteAndCallsEachOnce(string name, int sites)
    {
        var files = StartupSources.Files(Template(name), sites);

        Assert.Equal(sites + 1, files.Count);
        for (var site = 0; site < sites; site++)
        {
            var declared = "internal static class Site" + site + "\n";
            Assert.Contains(declared, files["Site" + site + ".cs"], StringComparison.Ordinal);
            Assert.Contains("sum += Site" + site + ".Run(items);\n", files["Sites.cs"], StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheTemplateOfStaticsHoldsAsManyReferencesAsTheStripesOfASite()
    {
        var statics = Template("Statics").Split('\n')
            .Where(line => line.StartsWith("    private static object? s", StringComparison.Ordinal))
            .Sum(line => line.Split(',').Length);

        Assert.Equal(SlotStripes.Count * SlotStripes.Apart, statics);
    }

    [Fact]
    public void ATemplateWithoutTheClassToCopyFails()
    {
        Assert.Throws<ToolFailure>(() => StartupSources.Files("internal static class Other\n{\n}\n", 2));
    }

    [Theory]
    [InlineData("")]
    [InlineData("startup")]
    [InlineData("startup -1")]
    [InlineData("started 5")]
    public void AnOutputWithoutAByteCountFails(string output)
    {
        Assert.Throws<ToolFailure>(() => StartupCost.Of(new Counted(1, output)));
    }

    [Fact]
    public void ThePerSiteFigureLeavesOutWhatEveryProcessPays()
    {
        var table = Table(24, 1100, Block);

        Assert.Equal(1100, table.PerSite(StartupArm.On, cost => cost.Bytes));
        Assert.Equal(1076, table.Extra(cost => cost.Bytes));
    }

    [Fact]
    public void ASiteThatBringsABlockOfStaticsAlongFails()
    {
        var failure = Assert.Single(StartupRule.Failures(Table(0, Block, Block)));

        Assert.StartsWith("FAIL a call site adds 1048.0 bytes", failure, StringComparison.Ordinal);
    }

    [Fact]
    public void ASiteBelowABlockOfStaticsPasses()
    {
        Assert.Empty(StartupRule.Failures(Table(0, 32, Block)));
    }

    [Fact]
    public void StaticsThatCostNothingFailThePositiveControl()
    {
        var failure = Assert.Single(StartupRule.Failures(Table(0, 0, 0)));

        Assert.StartsWith("FAIL positive control", failure, StringComparison.Ordinal);
    }

    [Fact]
    public void TheSummaryNamesTheShareOfTheStatics()
    {
        var text = StartupSummary.Build("aot-x", "cpu", Table(0, 2 * Block, Block));

        Assert.Contains("| per site | 0.0 | 2096.0 | 2096.0 | 1048.0 |", text, StringComparison.Ordinal);
        Assert.Contains("account for 50.0 percent", text, StringComparison.Ordinal);
    }

    private static string Template(string name) =>
        File.ReadAllText(Path.Join(RepoRoot.Find(), "tests", "Startup", name + ".cs")).ReplaceLineEndings("\n");

    private static StartupTable Table(long off, long on, long statics)
    {
        (StartupArm Arm, long Slope)[] arms =
            [(StartupArm.Off, off), (StartupArm.On, on), (StartupArm.Statics, statics)];
        return new StartupTable(arms
            .SelectMany(pair => StartupArm.Counts.Select(sites => (pair.Arm.Name, Sites: sites, pair.Slope)))
            .ToDictionary(cell => (cell.Name, cell.Sites), cell => Cost(5000 + cell.Sites * cell.Slope)));
    }

    private static StartupCost Cost(long value) => new(value, value);
}
