using LinqLite.Generator;
using Microsoft.CodeAnalysis;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReportPipelineTests
{
    private const string Chains =
        "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\nint[] a = { 1, 2, 3 "
            + "};\nIEnumerable<int> e = a;\nConsole.WriteLine(a.Where(x => x > 1).Select(x => x * "
            + "2).Sum());\nConsole.WriteLine(e.Where(x => x > 1).Count());\n";

    private const string SourceOutput = "SourceOutput";

    private const string Other = "class Other { public int Value = 1; }\n";

    private static readonly string[] Steps = [ReportTrackingNames.Entries, ReportTrackingNames.Collected,
        ReportTrackingNames.Active];

    [Fact]
    public void EditToAnUnrelatedFileLeavesEveryReportStepCachedOrUnchanged()
    {
        var run = Harness.RerunReport([Chains, Other], [Chains, Other.Replace("= 1", "= 2")]);

        foreach (var step in Steps.Append(SourceOutput))
        {
            Assert.NotEmpty(run.Reasons(step));
            Assert.All(run.Reasons(step), reason =>
                Assert.True(reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                    step + ": " + reason));
        }
    }

    [Fact]
    public void EditToTheChainFileModifiesTheReportEntries()
    {
        var run = Harness.RerunReport([Chains, Other], [Chains.Replace("x > 1).Select", "x > 10).Select"), Other]);

        Assert.Contains(IncrementalStepRunReason.Modified, run.Reasons(ReportTrackingNames.Entries));
        Assert.Contains(IncrementalStepRunReason.Modified, run.Reasons(ReportTrackingNames.Collected));
    }

    [Fact]
    public void ReportEntriesAreValueEquatableAndTheSameAcrossRuns()
    {
        var one = Harness.RerunReport([Chains], [Chains]).Values(ReportTrackingNames.Entries).OfType<ChainReportEntry>()
            .ToList();
        var two = Harness.RerunReport([Chains], [Chains]).Values(ReportTrackingNames.Entries).OfType<ChainReportEntry>()
            .ToList();

        Assert.NotEmpty(one);
        Assert.Equal(one, two);
        Assert.All(one.Zip(two), pair => Assert.NotSame(pair.First, pair.Second));
    }

    [Fact]
    public void NoReportStepHoldsACompilationANodeATreeASemanticModelOrASymbol()
    {
        var run = Harness.RerunReport([Chains, Other], [Chains, Other]);

        foreach (var step in Steps)
        {
            foreach (var value in run.Values(step))
            {
                Assert.Empty(PipelineAudit.Violations(value));
            }
        }
    }

    [Fact]
    public void EveryTrackedStepOfTheReportGeneratorIsNamed()
    {
        var run = Harness.RerunReport([Chains], [Chains]);

        Assert.Empty(Steps.Except(run.First.TrackedSteps.Keys));
    }
}
