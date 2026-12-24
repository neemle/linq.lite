using System.Collections.Immutable;
using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

[SharedFixture("OracleDocuments")]
public sealed class OracleDocumentsTests
{
    // The program is parsed once and moved to the second path; the first compilation can then be collected.
    private static readonly Lazy<((ImmutableArray<string> Names, ImmutableArray<string> Sources) Documents,
        SyntaxTree Moved)> First = new(() =>
        {
            var input = Harness.Parse(DefaultOracle.Shapes(CorpusRoots.All));
            return (Generate(input), input.WithFilePath("/checkout/one/tests/Oracle/Out/File0.cs"));
        });

    private static readonly Lazy<(ImmutableArray<string> Names, ImmutableArray<string> Sources)> Moved =
        new(() => Generate(First.Value.Moved));

    [Fact]
    public void NoFileLocalTypeNameOfTheOracleProgramIsDeclaredInTwoDocumentsOfOneNamespace()
    {
        var run = First.Value.Documents;

        var pairs = run.Sources.SelectMany(source => GeneratedDocuments.FileLocalTypes(source).Distinct()).ToList();

        Assert.True(run.Sources.Length > 1);
        Assert.Equal(pairs.Count, pairs.Distinct().Count());
        Assert.Equal(run.Names.Length, run.Names.Distinct().Count());
        Assert.True(pairs.Count(pair => pair.Name == "Carrier") > 1);
    }

    [Fact]
    public void TheOracleProgramGivesTheSameDocumentsUnderTwoCheckoutPaths()
    {
        Assert.Equal(First.Value.Documents.Names, Moved.Value.Names);
        Assert.Equal(First.Value.Documents.Sources, Moved.Value.Sources);
    }

    [Fact]
    public void NoOperationOfTheOracleDocumentsTakesTheOverflowSettingOfTheConsumer()
    {
        Assert.Empty(First.Value.Documents.Sources.SelectMany(OverflowContexts.Inherited).Distinct());
    }

    private static (ImmutableArray<string> Names, ImmutableArray<string> Sources) Generate(SyntaxTree input)
    {
        var run = Harness.Generate(input);
        return (run.Names, run.Sources);
    }
}
