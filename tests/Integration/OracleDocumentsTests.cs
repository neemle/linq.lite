using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture("OracleDocuments")]
public sealed class OracleDocumentsTests
{
    private static readonly Lazy<GeneratedRun> Here = new(() => Harness.Generate([DefaultOracle.Program.Source]));

    private static readonly Lazy<GeneratedRun> Moved = new(() =>
        Harness.Generate([DefaultOracle.Program.Source], "/checkout/one/tests/Oracle/Out"));

    [Fact]
    public void NoFileLocalTypeNameOfTheOracleProgramIsDeclaredInTwoDocumentsOfOneNamespace()
    {
        var run = Here.Value;

        var pairs = run.Sources.SelectMany(source => GeneratedDocuments.FileLocalTypes(source).Distinct()).ToList();

        Assert.True(run.Sources.Length > 1);
        Assert.Equal(pairs.Count, pairs.Distinct().Count());
        Assert.Equal(run.Names.Length, run.Names.Distinct().Count());
        Assert.True(pairs.Count(pair => pair.Name == "Carrier") > 1);
    }

    [Fact]
    public void TheOracleProgramGivesTheSameDocumentsUnderTwoCheckoutPaths()
    {
        Assert.Equal(Here.Value.Names, Moved.Value.Names);
        Assert.Equal(Here.Value.Sources, Moved.Value.Sources);
    }
}
