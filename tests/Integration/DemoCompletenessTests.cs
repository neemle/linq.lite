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
        Assert.Empty(Enum.GetValues<OperatorKind>().Where(Bound)
            .Except(plans.SelectMany(plan => plan.Stages).Select(stage => stage.Origin ?? stage.Operator)));
        Assert.Empty(TerminalForms.Tabled.Except(plans.Select(plan => plan.Terminal.Kind)));
        Assert.Empty(UnitTable.States.Except(plans.SelectMany(States)).Select(state => state.Kind));
    }

    // A later operator a program can write; the two ordered counts are steps of the table, written as Skip and Take.
    private static bool Bound(OperatorKind op) => !LaterOperators.First(op) && LaterOperators.Offered(op)
        && !OperatorTraits.Windows(op);

    private static IEnumerable<UnitState> States(ChainPlan plan)
    {
        var state = UnitTable.Start(plan.Root);
        yield return state;
        // The states behind a later link are not rows of family one: the walk of the table ends there.
        foreach (var stage in plan.Stages.TakeWhile(stage => !OperatorTraits.Later(stage.Operator)))
        {
            state = state.Next(stage.Operator)!;
            yield return state;
        }
    }
}
