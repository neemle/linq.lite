using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Start-up cost of a call site, generator on against off, and the share of its slot statics; gated for NativeAOT.
internal sealed class StartupCompareCommand(ToolContext? context = null) : ICommand
{
    private const string Program = "Startup";

    private const string Native = "aot";

    public string Name => "startup-compare";

    public int Run(string[] args)
    {
        if (args.Length != 3 || args[1] is not ("jit" or Native))
        {
            throw new ToolFailure("usage: startup-compare <label> <jit|aot> <dir of the builds>");
        }

        var work = Directory.CreateTempSubdirectory("startup-");
        try
        {
            var native = args[1] == Native;
            var table = Measure(args[2], native, Path.Join(work.FullName, "cg"));
            return Publish(args[0], native, table, context ?? ToolContext.Process);
        }
        finally
        {
            work.Delete(true);
        }
    }

    public static string Binary(string directory, StartupArm arm, int sites, bool native)
    {
        var build = Path.Join(directory, arm.Program(sites), arm.Mode);
        return native ? Path.Join(build, Program) : Path.Join(build, "bin", Program + ".dll");
    }

    private static int Publish(string label, bool native, StartupTable table, ToolContext tool)
    {
        StepSummary.Publish(StartupSummary.Build(label, HostCpu.Read(), table), tool);
        var failures = native ? StartupRule.Failures(table).ToList() : [];
        failures.ForEach(tool.Output.WriteLine);
        return failures.Count == 0 ? 0 : 1;
    }

    private static StartupTable Measure(string directory, bool native, string scratch)
    {
        var costs = new Dictionary<(string Arm, int Sites), StartupCost>();
        foreach (var arm in StartupArm.All)
        {
            foreach (var sites in StartupArm.Counts)
            {
                var binary = TimeCompareCommand.Binary(arm.Name, Binary(directory, arm, sites, native));
                var run = CachegrindRun.Count(scratch, binary.Command, binary.Variables);
                costs[(arm.Name, sites)] = StartupCost.Of(run);
            }
        }

        return new StartupTable(costs);
    }
}
