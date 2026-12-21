using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class MeasureSweepCommand : ICommand
{
    private const double LoadLimit = 8;

    public string Name => "measure-sweep";

    public int Run(string[] args)
    {
        if (args.Length != 4 || !int.TryParse(args[2], out var runs) || args[1] is not ("0" or "1"))
        {
            Console.Error.WriteLine("usage: measure-sweep <demo.dll> <gcConcurrent 0|1> <runs> <events-file>");
            return 2;
        }

        var variables = new Dictionary<string, string>
        {
            ["DOTNET_gcConcurrent"] = args[1],
            ["DOTNET_TieredPGO"] = "0",
            ["DOTNET_TieredCompilation"] = "0",
        };
        var withEvent = Sweep(args[0], variables, runs, args[3]);
        Console.WriteLine($"gcConcurrent={args[1]} runs={runs} runsWithEvent={withEvent}");
        return 0;
    }

    private static int Sweep(string demo, Dictionary<string, string> variables, int runs, string file)
    {
        var withEvent = 0;
        for (var run = 1; run <= runs; run++)
        {
            LoadGate.Wait(LoadLimit);
            var result = ProcessRunner.Capture("dotnet", [demo, "--measure"], variables);
            if (result.ExitCode != 0)
            {
                throw new ToolFailure($"run {run} exited with {result.ExitCode}");
            }

            var events = MeasureLines.Events(run, result.Errors);
            withEvent += events.Count > 0 ? 1 : 0;
            File.AppendAllLines(file, events.Select(e => $"{e.Run}\t{e.Scenario}\t{e.Kind}\t{e.Detail}"));
        }

        return withEvent;
    }
}
