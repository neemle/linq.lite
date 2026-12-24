using LinqLite.Emit;
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class DemoCompletenessTests
{
    private const string ImplicitUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.IO;
        global using System.Linq;
        global using System.Net.Http;
        global using System.Threading;
        global using System.Threading.Tasks;
        """;

    [Fact]
    public void EveryOperatorEveryTerminalAndEveryStateOfFamilyOneIsInAnInterceptedDemoChain()
    {
        var sources = Directory.EnumerateFiles(Path.Join(RepoRoot.Find(), "samples", "Demo"), "*.cs")
            .Order(StringComparer.Ordinal)
            .Select(File.ReadAllText);

        var plans = PlanCorpus.OfFiles([.. sources, ImplicitUsings]);

        Assert.Empty(Enum.GetValues<OperatorKind>()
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
