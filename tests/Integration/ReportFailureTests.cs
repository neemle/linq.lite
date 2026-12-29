using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace LinqLite.Integration.Tests;

// The report generator contains a chain it throws on as LinqGenerator does, and calls no such chain rewritten.
public sealed class ReportFailureTests
{
    private const string Chains =
        "using System;\nusing System.Linq;\n\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Sum());\n"
            + "Console.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Count());\n";

    [Fact]
    public void BothChainsAreReportedWhenNothingThrowsSoTheAssertionsBelowCanFail()
    {
        var run = Harness.Reporting(Chains, PlanBuilder.Attempt);

        Assert.Equal(2, Rewritten(run).Count);
    }

    [Fact]
    public void AChainWhosePlanningThrowsHasNoReportAndTheOtherChainKeepsIts() =>
        AssertOnlyTheCountIsReported(Harness.Reporting(Chains, Unplannable));

    [Fact]
    public void AChainWhoseRenderingThrowsIsNotReportedAsRewritten() =>
        AssertOnlyTheCountIsReported(Harness.Reporting(Chains, Unrenderable));

    [Fact]
    public void ALongChainWhosePlanningThrowsTakesNoWarningFromAnother()
    {
        var program = TwoLongChains();

        Assert.Equal(2, TooLong(Harness.Reporting(program, PlanBuilder.Attempt)));
        Assert.Equal(1, TooLong(Harness.Reporting(program, (model, walk, cancellationToken) =>
            LinkName.Of(walk.Links[^1]) == "Any"
                ? throw new InvalidOperationException("Failed while planning.")
                : PlanBuilder.Attempt(model, walk, cancellationToken))));
    }

    // A long chain is what the warning classifies in the default configuration, where the report ids are off.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothGeneratorsReturnAndTheRunResultRecordsTheChainWhoseClassificationThrows(bool reported)
    {
        var classified = 0;

        var runs = Harness.Both(TwoLongChains(), Unfindable, (model, walk, cancellationToken) =>
        {
            if (LinkName.Of(walk.Links[^1]) != "Any")
            {
                return PlanBuilder.Attempt(model, walk, cancellationToken);
            }

            classified++;
            throw new InvalidOperationException("Failed while planning.");
        }, reported);

        Assert.All(runs, run => Assert.Null(run.Exception));
        var failure = Assert.Single(runs[0].Diagnostics, one => one.Id == ReportDescriptors.ChainFailedId);
        Assert.Contains("InvalidOperationException: Failed while planning.",
            failure.GetMessage(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
        Assert.Equal(reported ? 2 : 1, classified);
        Assert.Equal(1, TooLong(runs[1]));
        Assert.Equal(reported, runs[1].Diagnostics.Any(one => one.Id == ReportDescriptors.RefusedId));
    }

    // Provenance: LINQ-571, FULL, round 1.
    [Fact]
    public void ClassificationFailureFixtureCompilesWithoutGenerators()
    {
        TestContext.Current.CancellationToken.ThrowIfCancellationRequested();

        var result = Harness.Classic(TwoLongChains());

        Assert.DoesNotContain(result.Diagnostics,
            diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
    }

    // Two chains over the limit: one ends in Count and one in Any, which the failing steps throw on.
    private static string TwoLongChains() => "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n"
        + ChainLimitPrograms.Single(
        "Other(new[] { 1 });\nstatic void Other<TItem>(TItem[] data) => Console.WriteLine(data"
        + ChainLimitPrograms.Links("N", ChainLimit.CallsBeforeTheLast + 1) + ".Any());");

    private static ChainPlan? Unfindable(SemanticModel model, InvocationExpressionSyntax end,
        CancellationToken cancellationToken) => end.ToString().EndsWith(".Any()", StringComparison.Ordinal)
            ? throw new InvalidOperationException("Failed while planning.")
            : ChainFinder.Find(model, end, cancellationToken);

    [Fact]
    public void ACancelledPlanningIsNotTakenForAFailedChain()
    {
        var run = Harness.Reporting(Chains, (_, _, _) => throw new OperationCanceledException());

        Assert.IsType<OperationCanceledException>(run.Exception);
    }

    private static void AssertOnlyTheCountIsReported(GeneratorRunResult run)
    {
        var message = Assert.Single(Rewritten(run));
        Assert.Contains("Count", message, StringComparison.Ordinal);
        Assert.DoesNotContain("Sum", message, StringComparison.Ordinal);
    }

    private static List<string> Rewritten(GeneratorRunResult run)
    {
        Assert.Null(run.Exception);
        return run.Diagnostics
            .Where(one => one.Id == ReportDescriptors.InterceptedId)
            .Select(one => one.GetMessage(System.Globalization.CultureInfo.InvariantCulture))
            .ToList();
    }

    private static int TooLong(GeneratorRunResult run)
    {
        Assert.Null(run.Exception);
        return run.Diagnostics.Count(one => one.Id == ReportDescriptors.ChainTooLongId);
    }

    private static bool Sums(ChainWalk walk) => LinkName.Of(walk.Links[^1]) == "Sum";

    private static PlanAttempt Unplannable(SemanticModel model, ChainWalk walk,
        CancellationToken cancellationToken) => Sums(walk)
            ? throw new InvalidOperationException("Failed while planning.")
            : PlanBuilder.Attempt(model, walk, cancellationToken);

    // A terminal of no kind, which the renderer has no row for.
    private static PlanAttempt Unrenderable(SemanticModel model, ChainWalk walk,
        CancellationToken cancellationToken)
    {
        var attempt = PlanBuilder.Attempt(model, walk, cancellationToken);
        return attempt.Plan is { } plan && Sums(walk)
            ? PlanAttempt.Accept(plan with { Terminal = plan.Terminal with { Kind = (TerminalKind)int.MaxValue } })
            : attempt;
    }
}
