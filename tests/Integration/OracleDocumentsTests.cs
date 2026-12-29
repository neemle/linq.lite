using System.Collections.Immutable;
using System.Globalization;
using LinqLite.Emit;
using LinqLite.Oracle;
using Microsoft.CodeAnalysis;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleDocumentsTests
{
    private const int Count = 32;

    public static TheoryData<int> Parts => [.. Enumerable.Range(0, Count).Select(part => new TheoryDataRow<int>(part)
        .WithTrait(TestListing.TurnTrait, part.ToString(CultureInfo.InvariantCulture)))];

    // Every shape twice in one case outgrows a CI job, so a shape key picks one compilation, parsed once and moved.
    [Theory]
    [MemberData(nameof(Parts))]
    public void TheOracleDocumentsNameEachFileLocalTypeOnceAndTakeNoCheckoutPathOrOverflowSetting(int part)
    {
        lock (OracleParts.Gate)
        {
            var input = Harness.Parse(DefaultOracle.Shapes(CorpusRoots.All, new ShardSpec(part, Count)));
            var first = Generate(input);
            var moved = Generate(input.WithFilePath("/checkout/one/tests/Oracle/Out/File0.cs"));

            AssertGenerated(first);
            AssertGenerated(moved);
            var pairs = first.Sources.SelectMany(source => GeneratedDocuments.FileLocalTypes(source).Distinct())
                .ToList();
            Assert.Equal(pairs.Count, pairs.Distinct().Count());
            Assert.Equal(first.Names.Length, first.Names.Distinct().Count());
            Assert.True(pairs.Count(pair => pair.Name == "Carrier") > 1);
            Assert.Equal(first.Names, moved.Names);
            Assert.Equal(first.Sources, moved.Sources);
            Assert.Empty(first.Sources.SelectMany(OverflowContexts.Inherited).Distinct());
        }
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
