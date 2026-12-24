using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoCompletenessTests
{
    [Fact]
    public void EveryOperatorEveryTerminalAndEveryStateOfFamilyOneIsInAnInterceptedDemoChain()
    {
        var plans = PlanCorpus.OfFiles(DemoProgram.Sources());

        Assert.Empty(Enum.GetValues<OperatorKind>().Where(LaterOperators.First)
            .Except(plans.SelectMany(plan => plan.Stages).Select(stage => stage.Operator)));
        Assert.Empty(Enum.GetValues<TerminalKind>().Except(plans.Select(plan => plan.Terminal.Kind)));
        Assert.Empty(UnitTable.States.Except(plans.SelectMany(States)).Select(state => state.Kind));
    }

    private static IEnumerable<UnitState> States(ChainPlan plan)
    {
        var state = UnitTable.Start(plan.Root);
        yield return state;
        foreach (var stage in plan.Stages)
        {
            state = state.Next(stage.Operator)!;
            yield return state;
        }
    }
}
