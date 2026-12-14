using LinqLite.Emit;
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
            select (fold.State!.Kind, kind);
        var answered =
            from state in Reachable(UnitTable.ListRoot)
            from kind in kinds
            where state.Answer(kind) is not null
            select (state.Kind, kind);

        Assert.Equal(answered.Order(), reached.Distinct().Order());
    }

    private static List<UnitState> Reachable(UnitState root)
    {
        var states = new List<UnitState> { root };
        for (var index = 0; index < states.Count; index++)
        {
            foreach (var op in Enum.GetValues<OperatorKind>())
            {
                if (states[index].Next(op) is { } next && !states.Contains(next))
                {
                    states.Add(next);
                }
            }
        }

        return states;
    }
}
