using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class RunTotalsTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "totals-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void TheCountersOfTheAssemblyElementOfARunnerResultAreRead()
    {
        var path = Write(Assembly("""total="9" errors="1" failed="2" skipped="3" not-run="4" """));

        Assert.Equal(new RunTotals(9, 1, 2, 3, 4), RunTotals.Read(path));
    }

    [Theory]
    [InlineData("""total="x" errors="0" failed="0" skipped="0" not-run="0" """)]
    [InlineData("""total="-1" errors="0" failed="0" skipped="0" not-run="0" """)]
    [InlineData("""total="1" errors="0" failed="0" skipped="0" """)]
    [InlineData("""errors="0" failed="0" skipped="0" not-run="0" """)]
    public void AnAssemblyWithoutAllFiveNumbersIsRefused(string attributes)
    {
        Assert.Throws<ToolFailure>(() => RunTotals.Read(Write(Assembly(attributes))));
    }

    [Theory]
    [InlineData("<assemblies />")]
    [InlineData("<assemblies><assembly /><assembly /></assemblies>")]
    public void ANumberOfAssemblyResultsOtherThanOneIsRefused(string xml)
    {
        Assert.Throws<ToolFailure>(() => RunTotals.Read(Write(xml)));
    }

    [Fact]
    public void TotalsAddUpAndAreCleanOnlyWhenNothingFailedWasSkippedOrLeftUnrun()
    {
        var sum = new RunTotals(5, 0, 0, 0, 0).Plus(new RunTotals(7, 0, 0, 0, 0));

        Assert.Equal(new RunTotals(12, 0, 0, 0, 0), sum);
        Assert.True(sum.Clean);
        Assert.False(sum.Plus(new RunTotals(1, 1, 0, 0, 0)).Clean);
        Assert.False(sum.Plus(new RunTotals(1, 0, 1, 0, 0)).Clean);
        Assert.False(sum.Plus(new RunTotals(1, 0, 0, 1, 0)).Clean);
        Assert.False(sum.Plus(new RunTotals(1, 0, 0, 0, 1)).Clean);
        Assert.True(RunTotals.None.Clean);
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    private static string Assembly(string attributes)
    {
        return $"""<assemblies schema-version="3"><assembly {attributes}/></assemblies>""";
    }

    private string Write(string xml)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".xml");
        File.WriteAllText(path, xml);
        return path;
    }
}
