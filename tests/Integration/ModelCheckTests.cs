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

        Assert.Empty(run.Diagnostics);
        var generated = Assert.Single(run.GeneratedSources).SourceText.ToString();
        Assert.Contains("Count", generated, StringComparison.Ordinal);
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

    private static string? Fault(params CsStatement[] body)
    {
        var run = new CsMethod(Cs.Type("void"), "Run") { Body = Cs.Body(body) };
        var holder = new CsTypeDeclaration(Neemle.CSharpComposer.Model.TypeKind.Class, "Holder")
        {
            Members = new Values<CsMember>([run]),
        };
        var space = new CsNamespace("Generated", new Values<CsNode>([holder]));
        return ModelCheck.Fault(new CsDocument(CsLanguageVersion.CSharp14) { Items = new Values<CsNode>([space]) });
    }

    private static Dictionary<string, string> On() => new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["TargetFrameworkIdentifier"] = ".NETCoreApp",
        ["TargetFrameworkVersion"] = "v10.0",
    };
}
