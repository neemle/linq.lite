using LinqLite.Emit;
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DocumentScopeTests
{
    private static readonly Lazy<GeneratedRun> Corpus = new(() => Harness.Generate([DocumentCorpus.Source]));

    [Fact]
    public void EveryDocumentDeclaresItsTypesInTheChildNamespaceNamedAfterItsFile()
    {
        var run = Corpus.Value;

        Assert.True(run.Sources.Length > 1);
        for (var index = 0; index < run.Sources.Length; index++)
        {
            var scope = "S" + GeneratedDocuments.Stem(run.Names[index]);
            var namespaces = GeneratedDocuments.Namespaces(run.Sources[index]);

            Assert.Equal([Emitter.GeneratedNamespace + "." + scope], namespaces);
        }
    }

    [Fact]
    public void NoFileLocalTypeNameIsDeclaredInTwoDocumentsOfOneNamespace()
    {
        var run = Corpus.Value;

        var declared = run.Sources.Select(GeneratedDocuments.FileLocalTypes).ToList();

        Assert.True(declared.Count(types => types.Any(type => type.Name == "Carrier")) > 1);
        var pairs = declared.SelectMany(types => types.Distinct()).ToList();
        Assert.Equal(pairs.Count, pairs.Distinct().Count());
        Assert.Equal(run.Names.Length, run.Names.Distinct().Count());
    }

    [Fact]
    public void TheSameSourcesGiveTheSameDocumentsOnTwoRunsAndUnderTwoCheckoutPaths()
    {
        var first = Harness.Generate([DocumentCorpus.Source]);
        var again = Harness.Generate([DocumentCorpus.Source]);
        var moved = Harness.Generate([DocumentCorpus.Source], "/checkout/one/tests/Out");
        var elsewhere = Harness.Generate([DocumentCorpus.Source], "/mnt/build/other");

        foreach (var other in new[] { again, moved, elsewhere })
        {
            Assert.Equal(first.Names, other.Names);
            Assert.Equal(first.Sources, other.Sources);
        }
    }

    [Fact]
    public void AParsedTreeMovedToAnotherPathGivesTheDocumentsOfASourceParsedThere()
    {
        var moved = Harness.Parse(DocumentCorpus.Source).WithFilePath("/checkout/one/tests/Out/File0.cs");

        var run = Harness.Generate(moved);

        var parsed = Harness.Generate([DocumentCorpus.Source], "/checkout/one/tests/Out");
        Assert.Equal(parsed.Output.SyntaxTrees.First().FilePath, run.Output.SyntaxTrees.First().FilePath);
        Assert.Equal(parsed.Names, run.Names);
        Assert.Equal(parsed.Sources, run.Sources);
    }

    [Fact]
    public void ANumberedCollisionOfTheHintNameGivesItsDocumentAScopeOfItsOwn()
    {
        var taken = new HashSet<string>(StringComparer.Ordinal);

        var first = HintNames.For("one key", taken);
        var second = HintNames.For("one key", taken);
        var other = HintNames.For("another key", taken);

        var scopes = new[] { first, second, other }.Select(HintNames.Scope).ToList();
        Assert.Equal(3, scopes.Distinct().Count());
        Assert.Equal("S" + Emitter.KeyHash("one key"), scopes[0]);
        Assert.Equal(scopes[0] + "_1", scopes[1]);
        Assert.All(scopes, scope => Assert.Matches("^[A-Za-z][A-Za-z0-9_]*$", scope));
    }

    [Theory]
    [InlineData("")]
    [InlineData("S.one")]
    [InlineData("1S")]
    [InlineData("S one")]
    public void AScopeThatIsNotOneIdentifierIsRefused(string scope)
    {
        var plan = EmitterPlans.Build("WS", TerminalKind.Count);

        Assert.Throws<ArgumentException>(() => Emitter.Emit([plan], scope));
    }

    [Fact]
    public void AFormWithoutAScopeNamesTheDocumentAfterItsKeyAndTwoShapesGetTwoNames()
    {
        var one = Emitter.Emit(EmitterPlans.Build("WS", TerminalKind.Count)).Render();
        var same = Emitter.Emit(PlanCorpus.AtOneLocation(EmitterPlans.Build("WS", TerminalKind.Count))).Render();
        var other = Emitter.Emit(EmitterPlans.Build("WW", TerminalKind.Count)).Render();

        Assert.Equal(GeneratedDocuments.Namespaces(one), GeneratedDocuments.Namespaces(same));
        Assert.NotEqual(GeneratedDocuments.Namespaces(one), GeneratedDocuments.Namespaces(other));
    }
}
