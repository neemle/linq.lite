using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite.Tools;

// TEMPORARY, diag/frame-fix: where the instructions of an untiered Count go, method by method, and the code the JIT made
// of it under valgrind. The tables say the x64 loop costs more than its text, and do not say where. Never merged.
internal static class DiagFrameProfile
{
    private const string Listing = "Count1_0 *Count1Loop* *WhereCount* *Counted* *GetCount*";
    private const string Hand = "hand";
    private const int Size = 10000;
    private const int Calls = 50;

    private static readonly string[] Profiled = ["array-where-count", "list-where-count"];

    public static void Run(string folder, IEnumerable<string> rows)
    {
        foreach (var row in rows.Where(Profiled.Contains))
        {
            // Further rows by hand: the old frame, the loop in a method of its own, and for a list the old frame with a
            // ReadOnlySpan local, which says whether the Span indexer alone costs the other loops over a list.
            (string Row, string Variant)[] points =
            [
                (row, "linq"), (row, "delegate"), (row, "inlined"), (row, Hand),
                (row + "-body", Hand), (row + "-kernel", Hand),
                .. row == "list-where-count" ? new[] { (row + "-readonly", Hand) } : [],
            ];
            foreach (var point in points)
            {
                var text = Table(folder, point.Row, point.Variant);
                File.WriteAllText(Path.Join(folder, $"profile.{point.Row}.{point.Variant}.md"), text);
                StepSummary.Publish(text);
            }
        }
    }

    private static string Table(string folder, string row, string variant)
    {
        var first = Costs(folder, row, variant, Calls);
        var second = Costs(folder, row, variant, Calls * 2);
        var each = second
            .Select(pair => (Name: pair.Key, Ir: (pair.Value - first.GetValueOrDefault(pair.Key)) / (double)Calls))
            .Where(method => method.Ir >= 1)
            .OrderByDescending(method => method.Ir)
            .ToList();
        var lines = each.Take(25).Select(method => $"| {Number(method.Ir)} | `{method.Name}` |\n");
        return $"### {row}, {variant}, {RuntimeInformation.RuntimeIdentifier}, n={Size}, total "
            + Number(each.Sum(method => method.Ir))
            + "\n\n| instructions per call | method |\n|---|---|\n" + string.Concat(lines) + "\n";
    }

    private static Dictionary<string, long> Costs(string folder, string row, string variant, int calls)
    {
        var directory = Directory.CreateDirectory(Path.Join(folder, "profile", $"{row}.{variant}.{calls}")).FullName;
        var build = (variant == Hand ? "linq" : variant) + "-jit";
        var counted = Path.Join(directory, "callgrind.out");
        Dictionary<string, string> variables = new()
        {
            ["DOTNET_gcConcurrent"] = "0",
            ["DOTNET_TieredCompilation"] = "0",
            ["DOTNET_TieredPGO"] = "0",
            ["DOTNET_ReadyToRun"] = "0",
            ["DOTNET_PerfMapEnabled"] = "1",
            ["DOTNET_JitDisasm"] = Listing,
            ["DOTNET_JitStdOutFile"] = Path.Join(folder, $"jit.{row}.{variant}.md"),
        };
        string[] arguments =
        [
            "--tool=callgrind", "--dump-instr=yes", "--compress-pos=no", "--compress-strings=no",
            "--callgrind-out-file=" + counted, "dotnet", Path.Join(folder, "pub", build, "InlineSpike.dll"), row,
            Number(Size), Number(calls), "1", variant == Hand ? Hand : "chain",
        ];
        var result = ProcessRunner.Capture("valgrind", arguments, variables);
        if (result.ExitCode != 0)
        {
            throw new ToolFailure($"diag-inline: callgrind exited {result.ExitCode} for {row} {variant}");
        }

        return Attributed(counted);
    }

    private static Dictionary<string, long> Attributed(string counted)
    {
        var lines = File.ReadAllLines(counted);
        var pid = lines.First(line => line.StartsWith("pid: ", StringComparison.Ordinal))[5..].Trim();
        var map = Methods("/tmp/perf-" + pid + ".map");
        var starts = map.Select(method => method.Start).ToArray();
        var costs = new Dictionary<string, long>(StringComparer.Ordinal);
        var module = "?";
        var call = false;
        foreach (var line in lines)
        {
            if (line.StartsWith("ob=", StringComparison.Ordinal))
            {
                module = Path.GetFileName(line[3..]);
            }
            else if (line.StartsWith("calls=", StringComparison.Ordinal))
            {
                call = true;
            }
            else if (line.StartsWith("0x", StringComparison.Ordinal))
            {
                // The line after calls= is the inclusive cost of the call, counted already in the callee.
                var parts = line.Split(' ');
                if (!call && parts.Length == 3)
                {
                    var at = Convert.ToUInt64(parts[0], 16);
                    var found = Array.BinarySearch(starts, at);
                    var place = found >= 0 ? found : ~found - 1;
                    var name = place >= 0 && at < map[place].End ? map[place].Name : module;
                    costs[name] = costs.GetValueOrDefault(name) + long.Parse(parts[2], CultureInfo.InvariantCulture);
                }

                call = false;
            }
        }

        return costs;
    }

    private static List<(ulong Start, ulong End, string Name)> Methods(string path) => File.ReadLines(path)
        .Select(line => line.Split(' ', 3))
        .Where(parts => parts.Length == 3)
        .Select(parts => (Start: Convert.ToUInt64(parts[0], 16), Size: Convert.ToUInt64(parts[1], 16), Name: parts[2]))
        .Select(method => (method.Start, End: method.Start + method.Size, method.Name))
        .OrderBy(method => method.Start)
        .ToList();

    private static string Number(double value) => value.ToString("F1", CultureInfo.InvariantCulture);

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
