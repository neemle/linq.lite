using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class InstrLegCommand(ToolContext? context = null) : ICommand
{
    public string Name => "instr-leg";

    public int Run(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ToolFailure("usage: instr-leg <sdk> <index>/<count> <out dir> <binaries dir>");
        }

        var tool = context ?? ToolContext.Process;
        var shard = ShardSpec.Parse(args[1]);
        var binaries = InstrBinaries.FromArtifacts(args[3], args[0], DemoCommit.Read(tool));
        var names = ExpectedNames.Read(RepoRoot.Find()).Where(shard.Owns).ToList();
        if (names.Count == 0)
        {
            throw new ToolFailure($"leg {args[1]} selects no scenario");
        }

        var plan = new LegPlan(shard, names, InstrCalls.From(tool.Variable("INSTR_CALLS")));
        var manifest = Measure(plan, binaries, tool);
        tool.Output.WriteLine($"wrote {ManifestFiles.Write(args[2], manifest)}");
        return 0;
    }

    private static LegManifest Measure(LegPlan plan, IReadOnlyList<InstrBinary> binaries, ToolContext tool)
    {
        var valgrind = ProcessRunner.Capture("valgrind", ["--version"]).Output.Trim();
        tool.Output.WriteLine(valgrind);
        var work = Directory.CreateTempSubdirectory("instr-");
        try
        {
            var scenarios = Scenarios(plan, binaries, Path.Combine(work.FullName, "cg"), tool);
            var host = new LegHost(valgrind, HostCpu.Read());
            return new LegManifest(plan.Shard, plan.Calls, host, plan.Names, scenarios);
        }
        finally
        {
            work.Delete(true);
        }
    }

    private static IReadOnlyList<ScenarioMeasure> Scenarios(
        LegPlan plan,
        IReadOnlyList<InstrBinary> binaries,
        string directory,
        ToolContext tool)
    {
        var jobs = InstrJobs.From(tool.Variable("INSTR_JOBS"));
        tool.Output.WriteLine($"measuring {plan.Names.Count} scenarios, {jobs} at a time");
        var measures = ParallelOrdered.Map(
            plan.Names,
            jobs,
            (name, index) => MeasureOwn(plan, binaries, Path.Join(directory, $"{index}"), name));
        foreach (var measure in measures)
        {
            tool.Output.WriteLine($"{measure.Name} {measure.Mark} {measure.NetsText()}");
        }

        return measures;
    }

    private static ScenarioMeasure MeasureOwn(LegPlan plan, IReadOnlyList<InstrBinary> all, string own, string name)
    {
        try
        {
            return ScenarioMeter.Measure(all, name, plan.Calls, own);
        }
        catch (ToolFailure failure)
        {
            throw new ToolFailure($"{name}: {failure.Message}");
        }
        finally
        {
            if (Directory.Exists(own))
            {
                Directory.Delete(own, true);
            }
        }
    }
}
