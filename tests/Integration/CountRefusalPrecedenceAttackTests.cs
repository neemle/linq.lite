// Provenance: item LINQ-242, rule 803 pass FULL, round 1.
using LinqLite.Generator;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class CountRefusalPrecedenceAttackTests
{
    [Theory]
    [InlineData("a", "Skip")]
    [InlineData("a", "Take")]
    [InlineData("new List<int>(a)", "Skip")]
    [InlineData("new List<int>(a)", "Take")]
    public void TheLinkWithNoEdgeFailsBeforeAnonymousIntermediateNeedsEmission(
        string root, string operation)
    {
        var source = ChainPrograms.Wrap(
            ChainPrograms.Array(5),
            "Console.WriteLine(" + root + "." + operation + "(1).Where(x => x > 0)." + operation
            + "(1).Append(1).Skip(1).Where(x => x > 0).Select(x => new { Value = x }).Count());");

        var run = Harness.Report(source);
        var entry = Assert.Single(ReportReader.Chains(run.Report));

        Assert.Equal(ReportDescriptors.RefusedId, entry.Id);
        Assert.Equal(operation + ".Where." + operation + ".Append.Skip.Where.Select.Count", entry.Chain);
        Assert.Equal(
            ("LinkOutsideUnitTable", "Where"),
            (entry.Reason, entry.Link));
    }
}
