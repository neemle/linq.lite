using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// TEMPORARY, LINQ-370: where the steady call of two list rows executes, and what the JIT of the host compiled.
// Remove it with its CI step before any merge.
internal sealed class DiagListKernelCommand : ICommand
{
    private const string Listed = "Count2* Sum2*";
    private const long Calls = 20000;
    private const int Shown = 40;

    private static readonly string[] Rows = ["hundred-list-where-select-count", "hundred-list-where-select-sum"];

    public string Name => "diag-linq370";

    public int Run(string[] args)
    {
        if (args.Length != 3)
        {
            throw new ToolUsage("usage: diag-linq370 <sdk> <out dir> <binaries dir>");
        }

        var binary = InstrBinaries.FromArtifacts(args[2], args[0], DemoCommit.Read(ToolContext.Process))
            .First(one => one.Label == InstrBinaries.OnJit);
        var folder = Directory.CreateDirectory(args[1]).FullName;
        foreach (var row in Rows)
        {
            Publish(folder, "table." + row, Table(binary, folder, row, args[0]));
            Publish(folder, "listing." + row, Listing(binary, folder, row, args[0]));
        }

        return 0;
    }

    private static void Publish(string folder, string name, string text)
    {
        File.WriteAllText(Path.Join(folder, name + ".md"), text);
        StepSummary.Publish(text);
    }

    private static string Table(InstrBinary binary, string folder, string row, string sdk)
    {
        var first = ByMethod(binary, folder, row, Calls);
        var second = ByMethod(binary, folder, row, Calls * 2);
        var each = first.Keys.Union(second.Keys)
            .Select(key => (Key: key, Value: (second.GetValueOrDefault(key) - first.GetValueOrDefault(key))
                / (double)Calls))
            .ToList();
        var lines = each.Where(one => Math.Abs(one.Value) >= 0.5)
            .OrderByDescending(one => one.Value)
            .Take(Shown)
            .Select(one => Line(one.Value, one.Key.Replace("|", "\\|", StringComparison.Ordinal)));
        return "### LINQ-370 where the steady call executes, " + row + ", generator on, untiered JIT, " + sdk
            + "\n\n| Ir per call | code |\n|---|---|\n" + string.Concat(lines)
            + Line(each.Sum(one => one.Value), "total") + "\n";
    }

    private static string Line(double value, string code) =>
        "| " + value.ToString("F1", CultureInfo.InvariantCulture) + " | " + code + " |\n";

    private static Dictionary<string, long> ByMethod(InstrBinary binary, string folder, string row, long calls)
    {
        var profile = Path.Join(folder, "instr." + row + "." + calls.ToString(CultureInfo.InvariantCulture));
        var started = DateTime.UtcNow.AddSeconds(-2);
        Valgrind(
            binary,
            ["--tool=callgrind", "--dump-instr=yes", "--dump-line=no", "--compress-pos=no",
                "--compress-strings=no", "--callgrind-out-file=" + profile],
            row,
            calls,
            new() { ["DOTNET_PerfMapEnabled"] = "1" });
        return Sum(Map(started), File.ReadLines(profile));
    }

    private static string Listing(InstrBinary binary, string folder, string row, string sdk)
    {
        var listing = Path.Join(folder, "jit." + row + ".asm");
        Valgrind(
            binary,
            ["--tool=none"],
            row,
            2,
            new() { ["DOTNET_JitDisasm"] = Listed, ["DOTNET_JitStdOutFile"] = listing });
        var text = File.Exists(listing) ? File.ReadAllText(listing) : "no listing was written\n";
        return "### LINQ-370 JIT listing, " + row + ", " + sdk + "\n\n```\n" + text + "```\n\n";
    }

    private static void Valgrind(
        InstrBinary binary,
        string[] options,
        string row,
        long calls,
        Dictionary<string, string> variables)
    {
        foreach (var pair in binary.Variables ?? ProcessRunner.NoVariables)
        {
            variables[pair.Key] = pair.Value;
        }

        var result = ProcessRunner.Capture(
            "valgrind",
            [.. options, .. binary.Command, "--repeat", row, calls.ToString(CultureInfo.InvariantCulture)],
            variables);
        if (result.ExitCode != 0)
        {
            var tail = string.Join('\n', result.Errors.Split('\n').TakeLast(30));
            throw new ToolFailure($"diag-linq370: valgrind exited {result.ExitCode} on {row}\n{tail}");
        }
    }

    // The perf map of the run just made: start address, size and method name, sorted by address.
    private static List<(long From, long To, string Method)> Map(DateTime started)
    {
        var file = new DirectoryInfo("/tmp").GetFiles("perf-*.map")
            .Where(one => one.LastWriteTimeUtc >= started)
            .OrderByDescending(one => one.Length)
            .FirstOrDefault();
        return file is null
            ? []
            : File.ReadLines(file.FullName).Select(Compiled).OrderBy(one => one.From).ToList();
    }

    private static (long From, long To, string Method) Compiled(string line)
    {
        var parts = line.Split(' ', 3);
        var from = Hex(parts[0]);
        return (from, from + Hex(parts[1]), parts[2]);
    }

    private static long Hex(string text) => long.Parse(
        text.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? text[2..] : text,
        NumberStyles.HexNumber,
        CultureInfo.InvariantCulture);

    private static Dictionary<string, long> Sum(
        List<(long From, long To, string Method)> map,
        IEnumerable<string> profile)
    {
        var sum = new Dictionary<string, long>(StringComparer.Ordinal);
        var (image, function, call) = (string.Empty, string.Empty, false);
        foreach (var line in profile)
        {
            if (line.StartsWith("ob=", StringComparison.Ordinal))
            {
                image = Path.GetFileName(line[3..]);
            }
            else if (line.StartsWith("fn=", StringComparison.Ordinal))
            {
                function = line[3..];
            }
            else if (line.StartsWith("calls=", StringComparison.Ordinal))
            {
                call = true;
            }
            else if (line.Length > 0 && char.IsAsciiDigit(line[0]))
            {
                // The line after calls= is the inclusive cost of that call, counted in the callee.
                Add(sum, map, line, image, function, call);
                call = false;
            }
        }

        return sum;
    }

    private static void Add(
        Dictionary<string, long> sum,
        List<(long From, long To, string Method)> map,
        string line,
        string image,
        string function,
        bool call)
    {
        if (call)
        {
            return;
        }

        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var key = At(map, Hex(parts[0])) ?? Outside(image, function);
        sum[key] = sum.GetValueOrDefault(key) + long.Parse(parts[1], CultureInfo.InvariantCulture);
    }

    private static string Outside(string image, string function) =>
        image == "???" ? "anonymous code not in the perf map (stubs)" : image + " " + function;

    private static string? At(List<(long From, long To, string Method)> map, long address)
    {
        var (low, high) = (0, map.Count - 1);
        while (low <= high)
        {
            var middle = (low + high) / 2;
            if (address < map[middle].From)
            {
                high = middle - 1;
            }
            else if (address >= map[middle].To)
            {
                low = middle + 1;
            }
            else
            {
                return "jit " + map[middle].Method;
            }
        }

        return null;
    }
}
