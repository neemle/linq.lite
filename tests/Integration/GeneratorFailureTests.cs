using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// One chain the generator throws on is named and left out; it takes no other chain with it (LINQ-575).
public sealed class GeneratorFailureTests
{
    private const string Chains =
        "using System;\nusing System.Linq;\n\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Sum());\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());\n";

    private const string Planning = "Failed while planning.";

    [Fact]
    public void BothChainsAreGeneratedWhenNothingThrowsSoTheAssertionsBelowCanFail()
    {
        var run = Harness.Switched(Chains, ChainFinder.Find, On())[0];

        Assert.Empty(run.Diagnostics);
        Assert.Equal(2, run.GeneratedSources.Length);
    }

    [Fact]
    public void AChainWhosePlanningThrowsIsNamedAndTheOtherChainStaysIntercepted()
    {
        var run = Harness.Switched(Chains, Unplannable, On())[0];

        var message = TheOnlyFailure(run);
        Assert.Contains("File0.cs(4,19)", message, StringComparison.Ordinal);
        Assert.Contains("InvalidOperationException: " + Planning, message, StringComparison.Ordinal);
    }

    [Fact]
    public void ADocumentWhoseRenderingThrowsIsNamedAndTheOtherDocumentIsGenerated()
    {
        var run = Harness.Switched(Chains, Unrenderable, On())[0];

        Assert.Contains("File0.cs(4,", TheOnlyFailure(run), StringComparison.Ordinal);
    }

    [Fact]
    public void ACancelledPlanningIsNotTakenForAFailedChain()
    {
        var run = Harness.Switched(Chains, Cancelled, On())[0];

        Assert.IsType<OperationCanceledException>(run.Exception);
        Assert.DoesNotContain(run.Diagnostics, one => one.Id == ReportDescriptors.ChainFailedId);
    }

    private static string TheOnlyFailure(GeneratorRunResult run)
    {
        Assert.Null(run.Exception);
        var failure = Assert.Single(run.Diagnostics);
        Assert.Equal(ReportDescriptors.ChainFailedId, failure.Id);
        Assert.Equal(DiagnosticSeverity.Warning, failure.DefaultSeverity);
        var generated = Assert.Single(run.GeneratedSources).SourceText.ToString();
        Assert.Contains("Count", generated, StringComparison.Ordinal);
        Assert.DoesNotContain("Sum", generated, StringComparison.Ordinal);
        return failure.GetMessage(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static bool Sums(InvocationExpressionSyntax end) =>
        end.ToString().EndsWith(".Sum()", StringComparison.Ordinal);

    private static ChainPlan? Unplannable(SemanticModel model, InvocationExpressionSyntax end,
        CancellationToken cancellationToken) => Sums(end)
            ? throw new InvalidOperationException(Planning)
            : ChainFinder.Find(model, end, cancellationToken);

    // A terminal of no kind, which the renderer has no row for.
    private static ChainPlan? Unrenderable(SemanticModel model, InvocationExpressionSyntax end,
        CancellationToken cancellationToken)
    {
        var plan = ChainFinder.Find(model, end, cancellationToken);
        return plan is not null && Sums(end)
            ? plan with { Terminal = plan.Terminal with { Kind = (TerminalKind)int.MaxValue } }
            : plan;
    }

    private static ChainPlan? Cancelled(SemanticModel model, InvocationExpressionSyntax end,
        CancellationToken cancellationToken) => throw new OperationCanceledException();

    private static Dictionary<string, string> On() => new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["TargetFrameworkIdentifier"] = ".NETCoreApp",
        ["TargetFrameworkVersion"] = "v10.0",
    };
}
