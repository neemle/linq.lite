using LinqLite.Emit;
using LinqLite.Oracle;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ListWalkTableTests
{
    public static TheoryData<RootKind> Roots => [.. Enum.GetValues<RootKind>()];

    [Theory]
    [MemberData(nameof(Roots))]
    public void EveryAnsweredCellStatesAWalkOfItsRoot(RootKind root)
    {
        foreach (var state in StatePaths.From(UnitTable.Start(root)).Keys)
        {
            foreach (var kind in Enum.GetValues<TerminalKind>().Where(kind => state.Answer(kind) is not null))
            {
                Assert.Equal(root == RootKind.Array, state.Walk(kind) == WalkForm.Array);
            }
        }
    }
}
