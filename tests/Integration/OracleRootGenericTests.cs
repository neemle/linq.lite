using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

// The oracle's chains over Range and Repeat at a generic site (LINQ-399), built and run as one program.
public sealed class OracleRootGenericTests
{
    private static readonly IReadOnlyList<ChainSpec> Chains = new OracleSet(
        [],
        [new FamilySelection(ChainFamily.Generated, RootGenericShapes.All().Count, RootGenericShapes.All(), false)])
        .Chains();

    [Fact]
    public void TheGeneratedFamilyHoldsAGenericSiteOverEveryGeneratedRoot()
    {
        var written = RootShapes.All().Where(shape => shape.Kind is not null).ToList();

        Assert.Equal(RootGenericShapes.All().Select(shape => shape.Key), written.Select(shape => shape.Key));
        Assert.Equal(RootTraits.Generators.Order(), written.Select(shape => shape.Root).Distinct().Order());
        Assert.All(written, shape => Assert.True(shape.Accepted, shape.Key));
    }

    [Theory]
    [InlineData(OptimizationLevel.Release)]
    [InlineData(OptimizationLevel.Debug)]
    public void EveryChainIsInterceptedAndGivesTheRecordsOfSystemLinq(OptimizationLevel level)
    {
        var program = ProgramWriter.Write(Chains);

        var classic = Harness.Classic(program);
        var run = Harness.Report(program);
        var generated = level == OptimizationLevel.Debug ? run.Result : Harness.Run(program, level);

        Assert.Empty(classic.Diagnostics);
        Assert.Empty(generated.Diagnostics);
        Assert.Null(classic.Failure);
        Assert.Null(generated.Failure);
        var expected = Lines(classic);
        Assert.Equal(Chains.Count, expected.Length);
        Assert.Equal(expected, Lines(generated));
        var shapes = RootGenericShapes.All();
        var reported = ReportReader.Chains(run.Report).ToList();
        Assert.Equal(shapes.Count, reported.Count);
        Assert.All(reported, item => Assert.Equal(Generator.ReportDescriptors.InterceptedId, item.Id));
        Assert.Equal(
            shapes.Sum(shape => shape.Sites.Sum(site => site.Interceptors)),
            Parity.InterceptorCount(generated));
    }

    private static string[] Lines(HarnessResult result) =>
        result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
}
