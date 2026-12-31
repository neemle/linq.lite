// Diagnostic only: one callgrind run by instruction address, its JIT code named from the runtime's perf map.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DiagCallgrind
{
    public static Dictionary<string, long> Costs(InstrBinary binary, string row, int calls, string outFile)
    {
        var start = new ProcessStartInfo("valgrind")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        string[] arguments =
        [
            "--tool=callgrind", "--dump-instr=yes", "--dump-line=no", "--compress-pos=no", "--compress-strings=no",
            $"--callgrind-out-file={outFile}", .. binary.Command,
            "--repeat", row, calls.ToString(CultureInfo.InvariantCulture),
        ];
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        Environment(start, binary);
        using var process = Process.Start(start) ?? throw new ToolFailure("valgrind did not start");
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        output.Wait();
        return process.ExitCode == 0
            ? Read(outFile, Map(process.Id))
            : throw new ToolFailure($"valgrind failed for {row}: {errors.Result}");
    }

    private static void Environment(ProcessStartInfo start, InstrBinary binary)
    {
        if (binary.Variables is not { } variables)
        {
            return;
        }

        foreach (var (name, value) in variables)
        {
            start.Environment[name] = value;
        }

        start.Environment["DOTNET_PerfMapEnabled"] = "1";
    }

    private static (long Start, long Size, string Name)[] Map(int process)
    {
        var path = $"/tmp/perf-{process.ToString(CultureInfo.InvariantCulture)}.map";
        if (!File.Exists(path))
        {
            return [];
        }

        return File.ReadLines(path)
            .Select(line => line.Split(' ', 3))
            .Where(parts => parts.Length == 3)
            .Select(parts => (Hex(parts[0]), Hex(parts[1]), parts[2]))
            .OrderBy(entry => entry.Item1)
            .ToArray();
    }

    private static long Hex(string text)
    {
        var digits = text.StartsWith("0x", StringComparison.Ordinal) ? text[2..] : text;
        return long.Parse(digits, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }

    private static Dictionary<string, long> Read(string outFile, (long Start, long Size, string Name)[] map)
    {
        var total = new Dictionary<string, long>(StringComparer.Ordinal);
        var starts = map.Select(entry => entry.Start).ToArray();
        var (module, function, called) = ("?", "?", false);
        foreach (var line in File.ReadLines(outFile))
        {
            if (line.StartsWith("ob=", StringComparison.Ordinal))
            {
                module = Path.GetFileName(line[3..]);
            }
            else if (line.StartsWith("fn=", StringComparison.Ordinal))
            {
                function = line[3..];
            }
            else if (line.StartsWith("0x", StringComparison.Ordinal) && !called)
            {
                var parts = line.Split(' ');
                var name = Named(map, starts, Hex(parts[0])) ?? $"{module}:{function}";
                total[name] = total.GetValueOrDefault(name) + long.Parse(parts[1], CultureInfo.InvariantCulture);
            }

            // The line after calls= carries the cost of the callee, which the callee's own lines already hold.
            called = line.StartsWith("calls=", StringComparison.Ordinal);
        }

        return total;
    }

    private static string? Named((long Start, long Size, string Name)[] map, long[] starts, long address)
    {
        var found = Array.BinarySearch(starts, address);
        var at = found >= 0 ? found : ~found - 1;
        return at >= 0 && address < map[at].Start + map[at].Size ? map[at].Name : null;
    }
}
