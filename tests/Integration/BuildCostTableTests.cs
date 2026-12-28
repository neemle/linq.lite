using System;
using System.Linq;
using Neemle.LinqLite.Tools;
using Xunit;

namespace LinqLite.Integration.Tests;

// The gates of the build costs: counts and bytes fail a build, a time never does (LINQ-519).
public sealed class BuildCostTableTests
{
    private static readonly BuildCostRow[] Good =
    [
        Row("Demo", true, 9000, "a", 2),
        Row("Demo", false, 8800, "b", 0),
        Row("Plain", true, 4000, "c", 0),
        Row("Plain", false, 4000, "c", 0),
    ];

    [Fact]
    public void RowsThatKeepEveryRuleHaveNoProblemAndTheCostOfALinkIsComputed()
    {
        Assert.Empty(BuildCostTable.Problems(Good));
        Assert.Contains("Demo: 100 assembly bytes per query link.", BuildCostTable.Render(Good, 10, 5),
            StringComparison.Ordinal);
    }

    [Fact]
    public void AStepThatRunsOnABuildThatCompilesNothingFails()
    {
        var rows = Good.ToArray();
        rows[0] = rows[0] with { RanOnNoOp = true };

        Assert.Contains("must run once per compile", Assert.Single(BuildCostTable.Problems(rows)),
            StringComparison.Ordinal);
    }

    [Fact]
    public void AProjectWithoutAQueryWhoseImageChangesAndARecordWithTheStepOffFail()
    {
        var changed = Good.ToArray();
        changed[2] = changed[2] with { Sha256 = "d" };
        var recorded = Good.ToArray();
        recorded[1] = recorded[1] with { Records = 1 };

        Assert.Contains("differs with the step on", Assert.Single(BuildCostTable.Problems(changed)),
            StringComparison.Ordinal);
        Assert.Contains("records with the step off", Assert.Single(BuildCostTable.Problems(recorded)),
            StringComparison.Ordinal);
    }

    private static BuildCostRow Row(string project, bool step, long bytes, string hash, int records) =>
        new(project, step, step, false, step, bytes, hash, 1, 1, records, "00:00:01");
}
