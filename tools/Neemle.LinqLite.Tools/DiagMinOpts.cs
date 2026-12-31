// Diagnostic only: which methods the runtime compiles with MinOpts under valgrind, and the gate with other variables.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DiagMinOpts
{
    public static void List(
        ToolContext tool,
        IReadOnlyList<InstrBinary> binaries,
        IReadOnlyList<string[]> rows,
        IReadOnlyList<string[]> extra)
    {
        foreach (var line in rows)
        {
            foreach (var binary in binaries.Where(binary => binary.Variables is not null))
            {
                Under(tool, binary, line[0], "valgrind");
                Under(tool, With(binary, extra), line[0], "valgrind " + Named(extra));
                Plain(tool, binary, line[0]);
            }
        }
    }

    public static IReadOnlyList<InstrBinary> Changed(
        IReadOnlyList<InstrBinary> binaries,
        IReadOnlyList<string[]> extra) =>
        binaries.Select(binary => binary.Variables is null ? binary : With(binary, extra)).ToList();

    public static string Named(IReadOnlyList<string[]> extra) =>
        string.Join(' ', extra.Select(line => line[0] + "=" + line[1]));

    private static InstrBinary With(InstrBinary binary, IReadOnlyList<string[]> extra)
    {
        var variables = new Dictionary<string, string>(binary.Variables!);
        foreach (var line in extra)
        {
            variables[line[0]] = line[1];
        }

        return binary with { Variables = variables };
    }

    private static void Under(ToolContext tool, InstrBinary binary, string row, string how)
    {
        var result = ProcessRunner.Capture(
            "valgrind", ["--tool=none", .. binary.Command, "--repeat", row, "2"], Summarised(binary));
        Print(tool, $"MINOPTS {row} {binary.Label} [{how}]", result.Output);
    }

    private static void Plain(ToolContext tool, InstrBinary binary, string row)
    {
        var result = ProcessRunner.Capture(
            binary.Command[0], [.. binary.Command.Skip(1), "--repeat", row, "2"], Summarised(binary));
        Print(tool, $"MINOPTS {row} {binary.Label} [plain]", result.Output);
    }

    private static Dictionary<string, string> Summarised(InstrBinary binary) =>
        new(binary.Variables!) { ["DOTNET_JitDisasmSummary"] = "1" };

    private static void Print(ToolContext tool, string label, string output)
    {
        var lines = output.Split('\n');
        var slow = lines.Where(text => text.Contains("MinOpts", StringComparison.Ordinal)).ToList();
        var all = lines.Count(text => text.Contains("JIT compiled", StringComparison.Ordinal));
        tool.Output.WriteLine($"{label} {slow.Count} of {all}");
        foreach (var text in slow.Take(40))
        {
            tool.Output.WriteLine($"{label}   {text.Trim()}");
        }
    }
}
