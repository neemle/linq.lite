using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListWalkTableTests
{
    public static TheoryData<RootKind> Roots => [.. Enum.GetValues<RootKind>()];

    [Theory]
    [MemberData(nameof(Roots))]
    public void EveryAnsweredCellStatesAWalkOfItsRoot(RootKind root)
    {
        var states = new List<UnitState> { UnitTable.Start(root) };
        for (var index = 0; index < states.Count; index++)
        {
            var state = states[index];
            states.AddRange(Enum.GetValues<OperatorKind>().Select(op => state.Next(op)!).Except(states).Distinct());
            foreach (var kind in Enum.GetValues<TerminalKind>().Where(kind => state.Answer(kind) is not null))
            {
                Assert.Equal(root == RootKind.Array, state.Walk(kind) == WalkForm.Array);
            }
        }
    }
}
