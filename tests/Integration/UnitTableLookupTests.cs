using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitTableLookupTests
{
    private static OperatorKind NoOperator => Enum.GetValues<OperatorKind>().Max() + 1;

    private static IEnumerable<OperatorKind> Held =>
        Enum.GetValues<OperatorKind>().Where(op => UnitTable.States.Any(state => state.Next(op) is not null));

    private static TerminalKind NoTerminal => Enum.GetValues<TerminalKind>().Max() + 1;

    public static TheoryData<RootKind> Roots()
    {
        var data = new TheoryData<RootKind>();
        foreach (var root in Enum.GetValues<RootKind>())
        {
            data.Add(root);
        }

        return data;
    }

    [Fact]
    public void StatesAreTheUnitKindsInOrder()
    {
        Assert.Equal(Enum.GetValues<UnitKind>(), UnitTable.States.Select(state => state.Kind));
    }

    [Fact]
    public void EveryNextStateIsTheStateOfItsKindInTheTable()
    {
        foreach (var state in UnitTable.States)
        {
            foreach (var op in Held)
            {
                var next = state.Next(op);

                Assert.NotNull(next);
                Assert.Same(UnitTable.States.Single(candidate => candidate.Kind == next.Kind), next);
            }
        }
    }

    [Fact]
    public void AnOperatorOutsideTheEnumHasNoNextStateFromAnyState()
    {
        foreach (var state in UnitTable.States)
        {
            Assert.Null(state.Next(NoOperator));
            Assert.Null(state.Next((OperatorKind)(-1)));
        }
    }

    [Fact]
    public void ATerminalOutsideTheEnumHasNoAnswerInAnyState()
    {
        foreach (var state in UnitTable.States)
        {
            Assert.Null(state.Answer(NoTerminal));
            Assert.Null(state.Answer((TerminalKind)(-1)));
        }
    }

    [Theory]
    [MemberData(nameof(Roots))]
    public void AnOperatorOutsideTheEnumIsTheFailingLinkWhereverItStands(RootKind root)
    {
        foreach (var prefix in Prefixes(3))
        {
            foreach (var terminal in Enum.GetValues<TerminalKind>())
            {
                var result = UnitTable.Fold(root, [.. prefix, NoOperator], terminal);

                Assert.False(result.Accepted);
                Assert.Equal(RefusalReason.LinkOutsideUnitTable, result.Refusal);
                Assert.Equal(prefix.Length, result.FailingLink);
            }
        }
    }

    private static IEnumerable<OperatorKind[]> Prefixes(int longest)
    {
        List<OperatorKind[]> level = [[]];
        for (var length = 0; length <= longest; length++)
        {
            foreach (var prefix in level)
            {
                yield return prefix;
            }

            level = [.. level.SelectMany(Extended)];
        }
    }

    private static IEnumerable<OperatorKind[]> Extended(OperatorKind[] prefix) =>
        Held.Select(op => (OperatorKind[])[.. prefix, op]);
}
