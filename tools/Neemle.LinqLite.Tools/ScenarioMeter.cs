using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ScenarioMeter
{
    public static ScenarioMeasure Measure(IReadOnlyList<InstrBinary> binaries, string name, long calls, string dir)
    {
        var runs = new List<RunCount>();
        var lines = new List<string>();
        foreach (var binary in binaries)
        {
            var baseline = binary.Run(dir, name, 0);
            var total = binary.Run(dir, name, calls);
            lines.AddRange(Lines(total.Output));
            runs.Add(new RunCount(binary.Label, baseline.Ir, total.Ir));
        }

        return new ScenarioMeasure(name, MarkOf(name, lines), runs);
    }

    public static string MarkOf(string name, IReadOnlyList<string> lines)
    {
        var distinct = lines.Distinct(StringComparer.Ordinal).ToList();
        if (distinct.Count != 1)
        {
            throw new ToolFailure($"{name}: the four runs printed different results\n{string.Join('\n', lines)}");
        }

        var fields = distinct[0].Split(' ');
        if (fields.Length < 2 || fields[0] != name)
        {
            throw new ToolFailure($"{name}: unexpected result line: {distinct[0]}");
        }

        return fields[1];
    }

    private static string[] Lines(string output)
    {
        return output.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }
}
