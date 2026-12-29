using LinqLite.Emit;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.CSharpComposer.Rendering;
using Xunit;

namespace LinqLite.Integration.Tests;

// The record a link of a query clause carries instead of InterceptsLocation (LINQ-511).
public sealed class QueryRecordEmissionTests
{
    private const string Consumer = """
        public class QuerySiteAttribute : System.Attribute { }
        public class QuerySite : System.Attribute { }
        public static class Program { public static void Main() { } }
        """;

    [Theory]
    [InlineData(TerminalKind.Count)]
    [InlineData(TerminalKind.ToList)]
    [InlineData(TerminalKind.Sum)]
    public void ALinkOfAClauseCarriesTheRecordOfThePlanAndNothingElseOfTheTextChanges(TerminalKind terminal)
    {
        var plan = EmitterPlans.Build("WS", terminal);

        var mixed = Render(Clauses(plan, 0, 1));

        var record = "[QuerySiteAttribute(1, \"";
        Assert.Equal(2, mixed.Split(record).Length - 1);
        Assert.Contains(record + plan.Stages[0].Location.Data + "\")]", mixed, StringComparison.Ordinal);
        Assert.Contains(record + plan.Stages[1].Location.Data + "\")]", mixed, StringComparison.Ordinal);
        Assert.Equal(Lines(Render(plan)).Count(line => line.Contains("[InterceptsLocation(")) - 2,
            Lines(mixed).Count(line => line.Contains("[InterceptsLocation(")));
        Assert.Contains("sealed file class QuerySiteAttribute", mixed, StringComparison.Ordinal);
    }

    [Fact]
    public void APlanOfCallsAloneDeclaresNoRecordType()
    {
        Assert.DoesNotContain("QuerySite", Render(EmitterPlans.Build("WS", TerminalKind.Count)),
            StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(EmitterTests.ConcretePlans), MemberType = typeof(EmitterTests))]
    public void TheTextOfAPlanOfCallsIsByteForByteThatOfItsQueryTwinWithoutTheRecord(
        string chain, TerminalKind terminal)
    {
        AssertOnlyTheRecordSetsTheQueryTwinApart(EmitterPlans.Build(chain, terminal));
    }

    [Theory]
    [MemberData(nameof(EmitterTests.GenericPlans), MemberType = typeof(EmitterTests))]
    public void TheTextOfAGenericPlanOfCallsIsByteForByteThatOfItsQueryTwinWithoutTheRecord(string chain)
    {
        AssertOnlyTheRecordSetsTheQueryTwinApart(EmitterPlans.Generic(chain));
    }

    [Fact]
    public void AQuerySiteAndACallSiteOfOneShapeShareOneFile()
    {
        var call = EmitterPlans.Build("WS", TerminalKind.Count);
        var query = Clauses(call, 0, 1);

        var text = Emitter.Emit([call, query]).Render();

        Assert.Equal(Emitter.ShareKey(call), Emitter.ShareKey(query));
        Assert.Equal(2, text.Split("[QuerySiteAttribute(").Length - 1);
    }

    [Theory]
    [InlineData(LanguageForm.Current)]
    [InlineData(LanguageForm.Older)]
    public void TheTextCompilesBesideAConsumerTypeOfTheNameAndTheRecordTypeIsOfTheGeneratedNamespace(
        LanguageForm language)
    {
        var plan = Clauses(EmitterPlans.Build("WS", TerminalKind.Count), 0, 1, 2) with { Language = language };
        var sources = new List<string> { Emitter.Emit(plan).Render(), Consumer };
        if (language == LanguageForm.Older)
        {
            sources.Add(Emitter.SharedAttribute().Render());
        }

        var compilation = QuerySites.Encoded((CSharpCompilation)Harness.Compiled(sources).Output);
        using var image = new MemoryStream();

        var emitted = compilation.Emit(image, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(emitted.Success, string.Join("\n", emitted.Diagnostics));
        var declared = Declared(compilation.GlobalNamespace)
            .Where(type => type.Name == "QuerySiteAttribute" && !type.ContainingNamespace.IsGlobalNamespace);
        Assert.StartsWith(Emitter.GeneratedNamespace,
            Assert.Single(declared).ContainingNamespace.ToDisplayString(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheKindOfALocationDoesNotChangeWhetherAPlanIsSupported()
    {
        var plan = EmitterPlans.Build("WSW", TerminalKind.Sum);

        Assert.Equal(Emitter.Check(plan), Emitter.Check(Clauses(plan, 0, 1, 2)));
    }

    // A clause at the terminal alone opens no gate, so the twin adds one record and the record types of a query.
    private static void AssertOnlyTheRecordSetsTheQueryTwinApart(ChainPlan plan)
    {
        var calls = Render(plan);
        var twin = Render(Clauses(plan, plan.Stages.Length));
        var at = plan.Terminal.Location;
        var record = "(" + at.Version + ", \"" + at.Data + "\")]";

        var restored = WithoutQueryTypes(twin)
            .Replace("[QuerySiteAttribute" + record, "[InterceptsLocation" + record, StringComparison.Ordinal);

        Assert.DoesNotContain("Query", calls, StringComparison.Ordinal);
        Assert.Equal(calls, restored);
    }

    private static string WithoutQueryTypes(string text)
    {
        var declared = CSharpSyntaxTree.ParseText(text, cancellationToken: TestContext.Current.CancellationToken)
            .GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Where(type => type.Identifier.Text is "QuerySiteAttribute" or "QueryGateAttribute")
            .OrderByDescending(type => type.SpanStart)
            .ToList();

        Assert.NotEmpty(declared);
        return declared.Aggregate(text, (rest, type) => rest.Remove(type.FullSpan.Start, type.FullSpan.Length));
    }

    private static IEnumerable<INamedTypeSymbol> Declared(INamespaceSymbol space) =>
        space.GetTypeMembers().Concat(space.GetNamespaceMembers().SelectMany(Declared));

    // The stages of the numbers, and for the number past the last stage the terminal, become clause links.
    private static ChainPlan Clauses(ChainPlan plan, params int[] links) => plan with
    {
        Stages = [.. plan.Stages.Select((stage, at) => links.Contains(at)
            ? stage with { Location = Clause(stage.Location) }
            : stage)],
        Terminal = links.Contains(plan.Stages.Length)
            ? plan.Terminal with { Location = Clause(plan.Terminal.Location) }
            : plan.Terminal,
    };

    private static Emit.Location Clause(Emit.Location location) => location with { Kind = SiteKind.QueryClause };

    private static string[] Lines(string text) => text.Split('\n');

    private static string Render(ChainPlan plan) => Emitter.Emit(plan).Render();
}
