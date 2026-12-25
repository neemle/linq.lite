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
    public void ASiteThatBringsABlockOfStaticsAlongFailsInBytesAndInInstructions()
    {
        var failures = StartupRule.Failures(Table(0, Block, Block)).ToList();

        Assert.Equal(2, failures.Count);
        Assert.StartsWith("FAIL a call site adds 1048.0 bytes", failures[0], StringComparison.Ordinal);
        Assert.StartsWith("FAIL a call site adds 1048.0 instructions", failures[1], StringComparison.Ordinal);
    }

    [Fact]
    public void ASiteBelowABlockOfOneStaticPasses()
    {
        Assert.Empty(StartupRule.Failures(Table(0, 8, 32)));
    }

    [Fact]
    public void ABlockOfOneStaticThatCostsNothingFailsThePositiveControl()
    {
        var failures = StartupRule.Failures(Table(0, 0, 0)).ToList();

        Assert.Equal(2, failures.Count);
        Assert.All(failures, failure => Assert.StartsWith("FAIL positive control", failure, StringComparison.Ordinal));
    }

    [Fact]
    public void TheSummaryNamesWhatASiteAddsOverSystemLinq()
    {
        var text = StartupSummary.Build("aot-x", "cpu", Table(0, 2 * Block, Block));

        Assert.Contains("| per site | 0.0 | 2096.0 |", text, StringComparison.Ordinal);
        Assert.Contains("A site adds over System.Linq: 2096.0 in one shared shape", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheMapLineCountsTheBlocksOfStaticsAndThoseOfTheSlotGate()
    {
        const string map = """
            <ObjectNodes>
              <GCStatics Name="app_Interceptors_Wide_1&lt;Tag0&gt;" Length="8" />
              <NonGCStatics Name="app_Interceptors_Far_1&lt;Tag0&gt;" Length="64" />
              <MethodCode Name="app_Interceptors_Wide_1__Slot" Length="90" />
            </ObjectNodes>
            """;

        Assert.Equal("map statics: all=2 Wide=1 Far=1", MapStatics.Line(new StringReader(map)));
    }

    [Fact]
    public void AMapThatDeclaresADocumentTypeIsRefused() => Assert.Throws<System.Xml.XmlException>(
        () => MapStatics.Line(new StringReader("<!DOCTYPE ObjectNodes []><ObjectNodes />")));

    private static string Template(string name) =>
        File.ReadAllText(Path.Join(RepoRoot.Find(), "tests", "Startup", name + ".cs")).ReplaceLineEndings("\n");

    private static StartupTable Table(long off, long on, long single)
    {
        long Slope(string arm) => arm == StartupArm.Off.Name ? off : arm == StartupArm.On.Name ? on : single;
        return new StartupTable(StartupArm.All
            .SelectMany(arm => StartupArm.Counts.Select(sites => (arm.Name, Sites: sites)))
            .ToDictionary(cell => (cell.Name, cell.Sites), cell => Cost(5000 + cell.Sites * Slope(cell.Name))));
    }

    private static StartupCost Cost(long value) => new(value, value);
}
