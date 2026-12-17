using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class InstrLegCommand : ICommand
{
    public string Name => "instr-leg";

    public int Run(string[] args)
    {
        if (args.Length != 3)
        {
            throw new ToolFailure("usage: instr-leg <sdk> <index>/<count> <out dir>");
        }

        var shard = ShardSpec.Parse(args[1]);
        var root = RepoRoot.Find();
        var names = ExpectedNames.Read(root).Where(shard.Owns).ToList();
        if (names.Count == 0)
        {
            throw new ToolFailure($"leg {args[1]} selects no scenario");
        }

        var manifest = Measure(new LegPlan(root, args[0], shard, names, InstrCalls.Read()));
        Console.WriteLine($"wrote {ManifestFiles.Write(args[2], manifest)}");
        return 0;
    }

    private static LegManifest Measure(LegPlan plan)
    {
        var valgrind = ProcessRunner.Capture("valgrind", ["--version"]).Output.Trim();
        Console.WriteLine(valgrind);
        var work = Directory.CreateTempSubdirectory("instr-");
        try
        {
            var binaries = InstrBinaries.Build(plan.Root, plan.Sdk, work.FullName);
            var scenarios = Scenarios(plan, binaries, Path.Combine(work.FullName, "cg"));
            var (index, count) = plan.Shard;
            return new LegManifest(index, count, plan.Calls, valgrind, HostCpu.Read(), plan.Names, scenarios);
        }
        finally
        {
            work.Delete(true);
        }
    }

    private static List<ScenarioMeasure> Scenarios(LegPlan plan, IReadOnlyList<InstrBinary> binaries, string directory)
    {
        var scenarios = new List<ScenarioMeasure>();
        foreach (var name in plan.Names)
        {
            var measure = ScenarioMeter.Measure(binaries, name, plan.Calls, directory);
            Console.WriteLine($"{measure.Name} {measure.Mark} {measure.NetsText()}");
            scenarios.Add(measure);
        }

        return scenarios;
    }
}
