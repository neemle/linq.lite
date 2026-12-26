using LinqLite.Emit;
using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class IncrementalPipelineTests
{
    private const string Chain =
        "using System;\nusing System.Linq;\n\nConsole.WriteLine(new[] { 1, 2, 3 }.Where(x => x > 1).Select(x => x * "
            + "2).Sum());\n";

    private const string SourceOutput = "SourceOutput";

    private const string Other = "class Other { public int Value = 1; }\n";

    private const string Query =
        "using System.Linq;\n\npublic static class Program\n{\n    public static void Main() => System.Console"
            + ".WriteLine((from x in new[] { 1, 2, 3 } where x > 1 select x).Count());\n}\n";

    private static readonly Dictionary<string, string> Rewriting = new()
    {
        ["LinqLiteEnabled"] = "true",
        ["LinqLiteEmbedded"] = "false",
        ["LinqLiteQueryRewrite"] = "true",
    };

    private static string Text(GeneratorRunResult run) =>
        string.Concat(run.GeneratedSources.Select(source => source.SourceText.ToString()));

    [Fact]
    public void EditToAnUnrelatedFileLeavesThePlanStepCachedAndTheCollectedStepUnchanged()
    {
        var run = Harness.Rerun([Chain, Other], [Chain, Other.Replace("= 1", "= 2")]);

        foreach (var step in new[] { TrackingNames.Plans, TrackingNames.Collected, SourceOutput })
        {
            Assert.NotEmpty(run.Reasons(step));
            Assert.All(run.Reasons(step), reason =>
                Assert.True(reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                    step + ": " + reason));
        }

        Assert.Single(run.Second.GeneratedSources);
        Assert.Equal(run.First.GeneratedSources[0].HintName, run.Second.GeneratedSources[0].HintName);
        Assert.Equal(run.First.GeneratedSources[0].SourceText.ToString(),
            run.Second.GeneratedSources[0].SourceText.ToString());
    }

    [Fact]
    public void EditToAnUnrelatedFileLeavesThePlanOfAQuerySiteCached()
    {
        var run = Harness.Rerun([Query, Other], [Query, Other.Replace("= 1", "= 2")], Rewriting);

        foreach (var step in new[] { TrackingNames.Queries, TrackingNames.Merged, SourceOutput })
        {
            Assert.NotEmpty(run.Reasons(step));
            Assert.All(run.Reasons(step), reason =>
                Assert.True(reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                    step + ": " + reason));
        }

        Assert.Contains("[QuerySiteAttribute(", Text(run.First), StringComparison.Ordinal);
        Assert.Equal(Text(run.First), Text(run.Second));
    }

    [Fact]
    public void TheRecordsOfQuerySitesDependOnNeitherTheOrderOfTheTreesNorTheCheckoutPath()
    {
        var second = Query.Replace("Program", "Second", StringComparison.Ordinal);

        var one = Harness.Generate([Query, second], Rewriting, "/checkout/one", reversed: false);
        var two = Harness.Generate([Query, second], Rewriting, "/checkout/one", reversed: true);
        var moved = Harness.Generate([Query, second], Rewriting, "/elsewhere/two", reversed: false);

        Assert.Contains("[QuerySiteAttribute(", string.Concat(one.Sources), StringComparison.Ordinal);
        Assert.Equal(one.Sources, two.Sources);
        Assert.Equal(one.Sources, moved.Sources);
    }

    [Fact]
    public void EditToTheChainFileModifiesThePlan()
    {
        var run = Harness.Rerun([Chain, Other], [Chain.Replace("x > 1", "x > 0"), Other]);

        Assert.Contains(IncrementalStepRunReason.Modified, run.Reasons(TrackingNames.Plans));
        Assert.Contains(IncrementalStepRunReason.Modified, run.Reasons(TrackingNames.Collected));
    }

    [Fact]
    public void PlanOutputIsValueEquatableAndTheSameAcrossRuns()
    {
        var one = Harness.Rerun([Chain], [Chain]).Values(TrackingNames.Plans).OfType<ChainPlan>().First();
        var two = Harness.Rerun([Chain], [Chain]).Values(TrackingNames.Plans).OfType<ChainPlan>().First();

        Assert.NotSame(one, two);
        Assert.Equal(one, two);
        Assert.Equal(one.GetHashCode(), two.GetHashCode());
    }

    [Fact]
    public void NoPipelineOutputHoldsACompilationANodeATreeASemanticModelOrASymbol()
    {
        var run = Harness.Rerun([Chain, Other], [Chain, Other]);

        foreach (var name in new[] { TrackingNames.Plans, TrackingNames.Collected, TrackingNames.Settings,
            TrackingNames.Active, TrackingNames.Optimized, TrackingNames.Configured, TrackingNames.Sources })
        {
            foreach (var value in run.Values(name))
            {
                Assert.Empty(PipelineAudit.Violations(value));
            }
        }
    }

    [Fact]
    public void AuditFlagsASyntaxNodeSoTheAssertionAboveCanFail()
    {
        var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("class C {}",
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.NotEmpty(PipelineAudit.Violations(new { Node = tree.GetRoot(TestContext.Current.CancellationToken) }));
    }

    [Fact]
    public void EveryTrackedStepOfTheGeneratorIsNamed()
    {
        var run = Harness.Rerun([Chain], [Chain]);

        Assert.Empty(new[] { TrackingNames.Active, TrackingNames.Collected, TrackingNames.Plans,
            TrackingNames.Settings, TrackingNames.Optimized, TrackingNames.Configured,
            TrackingNames.Sources }.Except(run.First.TrackedSteps.Keys));
    }
}
