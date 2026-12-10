using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class UnitFoldTests
{
    public static TheoryData<OperatorKind[], UnitKind?> Chains => new()
    {
        { [OperatorKind.Where], UnitKind.ArrayWhere },
        { [OperatorKind.Select], UnitKind.ArraySelect },
        { [OperatorKind.Where, OperatorKind.Select], UnitKind.ArrayWhereSelect },
        { [OperatorKind.Where, OperatorKind.Where], UnitKind.ArrayWhere },
        { [OperatorKind.Select, OperatorKind.Select], UnitKind.ArraySelect },
        { [OperatorKind.Where, OperatorKind.Select, OperatorKind.Select], UnitKind.ArrayWhereSelect },
        { [OperatorKind.Select, OperatorKind.Where], null },
        { [OperatorKind.Where, OperatorKind.Select, OperatorKind.Where], null },
        { [OperatorKind.Select, OperatorKind.Select, OperatorKind.Where], null },
    };

    [Theory]
    [MemberData(nameof(Chains))]
    public void FoldOverArrayRootGivesTheStateTheReferenceGives(OperatorKind[] operators, UnitKind? expected)
    {
        var state = UnitTable.Fold(RootKind.Array, operators);

        Assert.Equal(expected, state?.Kind);
    }

    [Fact]
    public void EmptyChainStaysAtTheStartState()
    {
        Assert.Same(UnitTable.Start(RootKind.Array), UnitTable.Fold(RootKind.Array, []));
    }

    [Fact]
    public void ReferenceClassOfEachStateIsNamed()
    {
        Assert.Null(UnitTable.ArrayRoot.ReferenceClass);
        Assert.Equal("ArrayWhereIterator", UnitTable.ArrayWhere.ReferenceClass);
        Assert.Equal("ArraySelectIterator", UnitTable.ArraySelect.ReferenceClass);
        Assert.Equal("ArrayWhereSelectIterator", UnitTable.ArrayWhereSelect.ReferenceClass);
    }
}
