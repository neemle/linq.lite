using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListWalkTests
{
    public static TheoryData<TerminalKind> Terminals => [.. Enum.GetValues<TerminalKind>()];

    [Theory]
    [MemberData(nameof(Terminals))]
    public void AListChangedByAnyLambdaGivesWhatSystemLinqGivesAtEverySite(TerminalKind kind)
    {
        var sites = ListWalkPrograms.Sites(kind);

        var result = Parity.Intercepted(ListWalkPrograms.Source(kind));

        Assert.Null(result.Failure);
        Assert.Equal(sites.Sum(site => site.Chain.Length + 1), Parity.InterceptorCount(result));
    }

    [Fact]
    public void TheChainsOfTheDifferentialReachEveryAnsweredCellOfTheListStates()
    {
        var kinds = Enum.GetValues<TerminalKind>();
        var reached =
            from chain in ListWalkPrograms.Chains()
            from kind in kinds
            let fold = UnitTable.Fold(RootKind.List, ListWalkPrograms.Operators(chain), kind)
            where fold.Accepted
            select (fold.State!.Kind, fold.State.Source?.Kind, kind);
        var answered =
            from state in StatePaths.From(UnitTable.ListRoot).Keys
            from kind in kinds
            where state.Answer(kind) is not null
            select (state.Kind, state.Source?.Kind, kind);

        Assert.Equal(answered.Distinct().Order(), reached.Distinct().Order());
    }
}
