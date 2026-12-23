using LinqLite.Emit;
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
        var shapes = OracleSpaces.Length(5, ChainWalk.TableShapes()).Count;

        Assert.Contains("mode: Length5 all " + shapes + " of " + shapes + " (exhaustive)", Program.Modes);
    }

    [Fact]
    public void TheExhaustiveLengthFiveFamilyHoldsEverySequenceOfFiveOperatorsWithEachTerminalOverBothRoots()
    {
        var ids = Program.Source.Split("Trace.Row(\"").Skip(1).Select(part => part.Split('"')[0])
            .Where(id => id.StartsWith("Length5.", StringComparison.Ordinal))
            .Select(id => string.Join('.', id.Split('.').Skip(1).SkipLast(1)))
            .Distinct()
            .ToList();

        Assert.Equal(2 * 32 * Enum.GetValues<TerminalKind>().Length, ids.Count);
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

        var roots = new[] { "Array", "List" };
        foreach (var suffix in roots.Select(root => " at link 4 of a chain over the " + root + " root"))
        {
            Assert.Contains(uncovered, branch => branch.EndsWith(suffix, StringComparison.Ordinal));
        }
    }
}
