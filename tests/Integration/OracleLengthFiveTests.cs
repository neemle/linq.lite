using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class OracleLengthFiveTests
{
    private static readonly OracleProgram Program = OracleProgram.Build();

    private static IEnumerable<string> Branches(string root) => Coverage.Required()
        .Where(branch => branch.StartsWith("null argument of ", StringComparison.Ordinal)
            && branch.EndsWith(" at link 4 of a chain over the " + root + " root", StringComparison.Ordinal));

    [Fact]
    public void TheLengthFiveFamilyNamesItsModeAndItsNumber()
    {
        Assert.Contains("mode: Length5 all 192 of 192 (exhaustive)", Program.Modes);
    }

    [Fact]
    public void TheExhaustiveLengthFiveFamilyHoldsEverySequenceOfFiveOperatorsWithEachTerminalOverBothRoots()
    {
        var ids = Program.Source.Split("Trace.Record(\"").Skip(1).Select(part => part.Split('"')[0])
            .Where(id => id.StartsWith("Length5.", StringComparison.Ordinal))
            .Select(id => string.Join('.', id.Split('.').Skip(1).SkipLast(1)))
            .Distinct()
            .ToList();

        Assert.Equal(192, ids.Count);
        Assert.All(ids, id => Assert.Equal(6, id.Split('.').Length - 1));
        Assert.Contains("Array.Where.Where.Where.Where.Where.Count", ids);
        Assert.Contains("List.Select.Select.Select.Select.Select.ToList", ids);
    }

    [Fact]
    public void TheFamilyHoldsAnInterceptedChainOverEachRootThatNullChecksTheFifthLink()
    {
        Assert.NotEmpty(Branches("Array"));
        Assert.NotEmpty(Branches("List"));
    }

    [Fact]
    public void TheFamilyIsReachedByTheCorpusSoEveryEntryRunsOverEveryShape()
    {
        var uncovered = Coverage.Uncovered(["nullPredicate", "nullSelector"]);

        foreach (var root in new[] { "Array", "List" })
        {
            var suffix = " at link 4 of a chain over the " + root + " root";
            Assert.Contains(uncovered, branch => branch.EndsWith(suffix, StringComparison.Ordinal));
        }
    }
}
