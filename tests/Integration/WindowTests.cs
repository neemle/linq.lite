using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class WindowTests
{
    public static TheoryData<TerminalKind> Terminals => [.. Enum.GetValues<TerminalKind>()];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void SkipAndTakeOverABareRootGiveWhatSystemLinqGivesForEveryPairOfCounts(TerminalKind kind) =>
        AssertSameForEveryPair(kind, WindowPrograms.Chains);

    [Theory]
    [MemberData(nameof(Terminals))]
    public void SkipAndTakeAroundASelectRunTheSelectorsAsSystemLinqDoesForEveryPairOfCounts(TerminalKind kind) =>
        AssertSameForEveryPair(kind, WindowPrograms.Selected);

    [Theory]
    [MemberData(nameof(Terminals))]
    public void AWhereAfterAWindowRunsItsLambdasAsSystemLinqDoesForEveryPairOfCounts(TerminalKind kind) =>
        AssertSameForEveryPair(kind, WindowPrograms.Filtered);

    private static void AssertSameForEveryPair(TerminalKind kind, string[] chains)
    {
        var result = Parity.Intercepted(WindowPrograms.Source(kind, chains));

        var arguments = result.Output.Split('\n').Length;
        Assert.True(arguments > 1000, "the program printed " + arguments + " lines");
        Assert.Equal(
            WindowPrograms.Calls(kind) * WindowPrograms.Sites(chains).Sum(site => site.Chain.Length + 1),
            Parity.InterceptorCount(result));
    }
}
