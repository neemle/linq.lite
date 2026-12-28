using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.CSharpComposer;
using Neemle.CSharpComposer.Model;
using Xunit;

namespace LinqLite.Integration.Tests;

// The check of a model's names before it is rendered: it finds each kind of break, passes the code that C# accepts,
// and a chain that fails it is left to System.Linq and reported with its reason.
public sealed class ModelCheckTests
{
    private const string Chains =
        "using System;\nusing System.Linq;\n\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Sum());\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());\n";

    [Fact]
    public void ScopesThatRepeatANameApartAreSound()
    {
        var first = Cs.Block(Declared("x"), Used("x"));
        var second = Cs.Block(Declared("x"), Used("x"));
        var lambda = Cs.Statement(Cs.Assign(
            Cs.Id("given"), Cs.Lambda(Cs.Id("given"), Cs.LambdaParameter("given"))));

        Assert.Null(Fault(Declared("given"), first, second, lambda, Used("given")));
    }

    [Fact]
    public void AnUndeclaredNameIsFound() =>
        Assert.Equal("No declaration of 'upper'.", Fault(Cs.Block(Declared("upper")), Used("upper")));

    [Fact]
    public void ANameDeclaredTwiceInOneScopeIsFound() =>
        Assert.Equal("'x' is declared twice.", Fault(Declared("x"), Declared("x")));

    [Fact]
    public void ANameOfAnOuterBlockDeclaredAgainIsFound() =>
        Assert.Equal("'x' is declared twice.", Fault(Declared("x"), Cs.Block(Declared("x"))));

    [Fact]
    public void ANameDeclaredAfterABlockThatDeclaresItIsFound() =>
        Assert.Equal("'x' is declared twice.", Fault(Cs.Block(Declared("x")), Declared("x")));

    [Fact]
    public void AHelperNoDeclaredTypeHasIsFound() => Assert.Equal(
        "No member 'Fill' in 'Holder'.",
        Fault(Cs.Statement(Cs.TypeReference(Cs.Type("Holder")).Member("Fill").Call())));

    [Fact]
    public void ACallOfAHelperNothingDeclaresIsFound() =>
        Assert.Equal("No declaration of 'Fill'.", Fault(Cs.Statement(Cs.Id("Fill").Call())));

    [Fact]
    public void ATypeNothingDeclaresIsFound() =>
        Assert.Equal("No type 'ListBuilder'.", Fault(Cs.Local(Cs.Type("ListBuilder"), "builder")));

    [Fact]
    public void TheNamesOfTheImportsNeedNoDeclaration() => Assert.Null(Fault(
        Cs.Local(Cs.Generic("List", Cs.Type("int")), "list"),
        Cs.Statement(Cs.Id("Array").Member("Clear").Call(Cs.Id("list")))));

    [Fact]
    public void AChainWhoseModelFailsTheCheckIsLeftOutAndTheOtherChainStaysIntercepted()
    {
        var run = Harness.Switched(Chains, Unsound, On())[0];

        var failure = Assert.Single(run.Diagnostics);
        Assert.Equal(ReportDescriptors.ChainFailedId, failure.Id);
        Assert.Contains("at File0.cs(4,55) with GeneratedCodeNotSound: No type 'Missing'", Message(failure),
            StringComparison.Ordinal);
        var generated = Assert.Single(run.GeneratedSources).SourceText.ToString();
        Assert.Contains("Count", generated, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChainWhoseDocumentFailsTheCheckIsNamedAndReportedRefused(bool core)
    {
        var properties = On();
        properties["LinqLiteCore"] = core ? "true" : "false";

        var runs = Harness.BothRefusing(Chains, document => SumOf(document.Render(), core) ? "unsound" : null,
            properties);

        var failure = Assert.Single(runs[0].Diagnostics);
        Assert.Equal(ReportDescriptors.ChainFailedId, failure.Id);
        Assert.Equal(DiagnosticSeverity.Warning, failure.DefaultSeverity);
        Assert.Contains("at File0.cs(4,55) with GeneratedCodeNotSound: unsound", Message(failure),
            StringComparison.Ordinal);
        Assert.Single(runs[0].GeneratedSources);
        var chains = runs[1].Diagnostics
            .Where(one => one.Id is ReportDescriptors.InterceptedId or ReportDescriptors.RefusedId)
            .Select(one => Message(one))
            .ToList();
        Assert.Equal(["Refused [GeneratedCodeNotSound] Where.Sum", "Intercepted Where.Count"], chains);
    }

    private static bool SumOf(string document, bool core) => document.Contains("Sum", StringComparison.Ordinal)
        && document.Contains(" Walk(", StringComparison.Ordinal) == core;

    private static string Message(Diagnostic diagnostic) =>
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture);

    [Fact]
    public void ALambdaRepeatsAnOuterNameOnlyFromCSharp8On()
    {
        var lambda = Cs.Statement(Cs.Assign(
            Cs.Id("given"), Cs.Lambda(Cs.Id("given"), Cs.LambdaParameter("given"))));

        Assert.Equal(
            "'given' is declared twice.",
            Fault(CsLanguageVersion.CSharp7_3, Declared("given"), lambda));
        Assert.Null(Fault(Declared("given"), lambda));
    }

    [Theory]
    [InlineData("ref", null, true)]
    [InlineData("out", null, true)]
    [InlineData("ref", "out", false)]
    [InlineData("scoped ref", "ref", false)]
    [InlineData(null, null, false)]
    public void TwoMethodsMayDifferByReferenceAgainstValueOnly(string? first, string? second, bool sound)
    {
        var holder = Holder(Taking(first), Taking(second));

        Assert.Equal(sound, Fault(CsLanguageVersion.CSharp14, holder) is null);
    }

    // Two chains of one shape share a document. A check that refuses it leaves each chain to a document of its own.
    [Fact]
    public void ASharedDocumentThatFailsTheCheckIsMadeAgainChainByChain()
    {
        const string Twice = "using System;\nusing System.Linq;\n\n"
            + "Console.WriteLine(A.Run(new[] { 3 }) + B.Run(new[] { 3 }));\n"
            + "static class A { public static int Run(int[] a) => a.Where(x => x > 1).Sum(); }\n"
            + "static class B { public static int Run(int[] a) => a.Where(x => x > 2).Sum(); }\n";

        var whole = Harness.Refusing(Twice, _ => null);
        var run = Harness.Refusing(
            Twice, document => GeneratedShapes.Locations([document.Render()]).Length > 2 ? "shared" : null);

        Assert.Single(whole.GeneratedSources);
        Assert.Equal(2, run.GeneratedSources.Length);
        Assert.Empty(run.Diagnostics);
        Assert.Empty(GeneratedShapes.Disagreements(
            Twice,
            Harness.Report(Twice).Report,
            run.GeneratedSources.Select(source => source.SourceText.ToString())));
    }

    [Fact]
    public void TheReportNamesTheReason()
    {
        var run = Harness.Reporting(Chains, (model, walk, token) =>
        {
            var attempt = PlanBuilder.Attempt(model, walk, token);
            return attempt.Plan is { } plan ? attempt with { Plan = Broken(plan) } : attempt;
        });

        var reasons = run.Diagnostics
            .Where(one => one.Id == ReportDescriptors.RefusedId)
            .Select(one => one.Properties[ReportDescriptors.ReasonProperty]);
        Assert.Equal([nameof(RefusalReason.GeneratedCodeNotSound), nameof(RefusalReason.GeneratedCodeNotSound)],
            reasons);
    }

    // An element type that nothing declares, so the model names a type it has not.
    private static ChainPlan Broken(ChainPlan plan) => plan with { ElementType = "Missing" };

    private static ChainPlan? Unsound(SemanticModel model, InvocationExpressionSyntax end,
        CancellationToken cancellationToken)
    {
        var plan = ChainFinder.Find(model, end, cancellationToken);
        return plan is not null && end.ToString().EndsWith(".Sum()", StringComparison.Ordinal) ? Broken(plan) : plan;
    }

    private static CsStatement Declared(string name) => Cs.Local(Cs.Type("int"), name, Cs.Literal(0));

    private static CsStatement Used(string name) => Cs.Statement(Cs.PostIncrement(Cs.Id(name)));

    private static string? Fault(params CsStatement[] body) => Fault(CsLanguageVersion.CSharp14, body);

    private static string? Fault(CsLanguageVersion version, params CsStatement[] body) =>
        Fault(version, Holder(new CsMethod(Cs.Type("void"), "Run") { Body = Cs.Body(body) }));

    private static CsMethod Taking(string? modifier) => new(Cs.Type("void"), "Take")
    {
        Parameters = new Values<CsParameter>([new CsParameter(Cs.Type("int"), "a") { Modifier = modifier }]),
        Body = Cs.Body(),
    };

    private static CsTypeDeclaration Holder(params CsMethod[] methods) =>
        new(Neemle.CSharpComposer.Model.TypeKind.Class, "Holder") { Members = new Values<CsMember>([.. methods]) };

    private static string? Fault(CsLanguageVersion version, CsTypeDeclaration holder)
    {
        var space = new CsNamespace("Generated", new Values<CsNode>([holder]));
        return ModelCheck.Fault(new CsDocument(version) { Items = new Values<CsNode>([space]) });
    }

    private static Dictionary<string, string> On() => new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["TargetFrameworkIdentifier"] = ".NETCoreApp",
        ["TargetFrameworkVersion"] = "v10.0",
    };
}
