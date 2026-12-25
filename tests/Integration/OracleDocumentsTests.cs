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
    private static readonly Lazy<((ImmutableArray<string> Names, ImmutableArray<string> Sources,
        ImmutableArray<string> Diagnostics) Documents, SyntaxTree Moved)> First = new(() =>
        {
            var input = Harness.Parse(DefaultOracle.Shapes(CorpusRoots.All));
            return (Generate(input), input.WithFilePath("/checkout/one/tests/Oracle/Out/File0.cs"));
        });

    private static readonly Lazy<(ImmutableArray<string> Names, ImmutableArray<string> Sources,
        ImmutableArray<string> Diagnostics)> Moved = new(() => Generate(First.Value.Moved));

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
        AssertGenerated(First.Value.Documents);
        AssertGenerated(Moved.Value);
        Assert.Equal(First.Value.Documents.Names, Moved.Value.Names);
        Assert.Equal(First.Value.Documents.Sources, Moved.Value.Sources);
    }

    [Fact]
    public void NoOperationOfTheOracleDocumentsTakesTheOverflowSettingOfTheConsumer()
    {
        AssertGenerated(First.Value.Documents);
        Assert.Empty(First.Value.Documents.Sources.SelectMany(OverflowContexts.Inherited).Distinct());
    }

    // Documents that the generator did not write would agree with each other and hold no operation.
    private static void AssertGenerated((ImmutableArray<string> Names, ImmutableArray<string> Sources,
        ImmutableArray<string> Diagnostics) run)
    {
        Assert.Empty(run.Diagnostics);
        Assert.True(run.Sources.Length > 1);
    }

    private static (ImmutableArray<string> Names, ImmutableArray<string> Sources, ImmutableArray<string> Diagnostics)
        Generate(SyntaxTree input)
    {
        var run = Harness.Generate(input);
        return (run.Names, run.Sources, [.. run.DriverDiagnostics.Select(diagnostic => diagnostic.ToString())]);
    }
}
