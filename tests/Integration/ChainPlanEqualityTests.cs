using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ChainPlanEqualityTests
{
    private static ChainPlan Build(string elementType = "int", string where = "global::System.Func<int, bool>")
    {
        var whereAt = new Location(1, "data-where", "Program.cs(5,10)");
        var selectAt = new Location(1, "data-select", "Program.cs(5,30)");
        var countAt = new Location(1, "data-count", "Program.cs(5,50)");
        return new ChainPlan(
            RootKind.Array,
            elementType,
            [
                new Stage(OperatorKind.Where, where, elementType, whereAt),
                new Stage(OperatorKind.Select, "global::System.Func<int, string>", "string", selectAt),
            ],
            new Terminal(TerminalKind.Count, "int", countAt),
            [new TypeParameter("T", ["class", "global::System.IDisposable"])]);
    }

    [Fact]
    public void PlansBuiltFromEqualValuesAreEqual()
    {
        var first = Build();
        var second = Build();

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void PlansDifferWhenAnyValueDiffers()
    {
        Assert.NotEqual(Build(), Build(elementType: "long"));
        Assert.NotEqual(Build(), Build(where: "global::System.Func<int, int>"));
    }

    [Fact]
    public void PlansDifferWhenStagesDifferInOrderOrCount()
    {
        var plan = Build();
        var reversed = plan with { Stages = [plan.Stages[1], plan.Stages[0]] };
        var shorter = plan with { Stages = [plan.Stages[0]] };

        Assert.NotEqual(plan, reversed);
        Assert.NotEqual(plan, shorter);
    }

    [Fact]
    public void DefaultAndEmptyArraysAreEqual()
    {
        Assert.Equal(default, EquatableArray.Create<int>([]));
    }
}
