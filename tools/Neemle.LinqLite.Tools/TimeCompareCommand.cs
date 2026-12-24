using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Measures the run time of every demo scenario, generator on against off, on the machine it runs on, and reports.
// It exits 0 whatever it finds; only a run that cannot measure fails.
internal sealed class TimeCompareCommand(ToolContext? context = null) : ICommand
{
    // Untiered, and without the precompiled framework code, so System.Linq is compiled as the generated code is.
    private static readonly Dictionary<string, string> Jit = new()
    {
        ["DOTNET_TieredCompilation"] = "0",
        ["DOTNET_TieredPGO"] = "0",
        ["DOTNET_ReadyToRun"] = "0",
    };

    public string Name => "time-compare";

    public static InstrBinary Binary(string label, string path)
    {
        return path.EndsWith(".dll", StringComparison.Ordinal)
            ? new InstrBinary(label, ["dotnet", path], Jit)
            : new InstrBinary(label, [path], null);
    }

    public int Run(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ToolFailure("usage: time-compare <label> <off binary> <on binary> <out dir>");
        }

        var names = ExpectedNames.Read(RepoRoot.Find());
        var samples = TimeRounds.Run(names, Binary("off", args[1]), Binary("on", args[2]));
        Save(args[3], args[0], samples);
        Publish(args[0], samples.Select(TimeRow.Of).ToList(), context ?? ToolContext.Process);
        return 0;
    }

    public static void Publish(string label, IReadOnlyList<TimeRow> rows, ToolContext tool)
    {
        StepSummary.Publish(TimeSummary.Build(label, HostCpu.Read(), rows), tool);
        var slower = rows.Count(r => r.On.Outcome == TimeOutcome.Slower);
        if (slower > 0)
        {
            var text = $"{slower} scenarios slower than System.Linq beyond the margin, see the job summary";
            tool.Output.WriteLine($"::warning title=Run time {label}::{text}");
        }
    }

    private static void Save(string directory, string label, IReadOnlyList<TimeSamples> samples)
    {
        Directory.CreateDirectory(directory);
        var lines = samples.SelectMany(Lines).Prepend("scenario\tround\toff\ton\tcontrol");
        File.WriteAllLines(Path.Join(directory, $"time-{label}.tsv"), lines);
    }

    private static IEnumerable<string> Lines(TimeSamples samples)
    {
        return Enumerable.Range(0, samples.Off.Count).Select(round => string.Create(
            CultureInfo.InvariantCulture,
            $"{samples.Name}\t{round}\t{samples.Off[round]}\t{samples.On[round]}\t{samples.Control[round]}"));
    }
}
