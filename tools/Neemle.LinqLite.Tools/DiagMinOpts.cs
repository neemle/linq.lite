// Diagnostic only: how many methods the runtime compiles with MinOpts under valgrind, per variant of the run.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DiagMinOpts
{
    // A line of variants.txt: "env NAME VALUE" sets a variable, "flag OPTION" passes one to valgrind.
    public static void List(
        ToolContext tool,
        IReadOnlyList<InstrBinary> binaries,
        IReadOnlyList<string[]> rows,
        IReadOnlyList<string[]> variants)
    {
        foreach (var line in rows)
        {
            foreach (var binary in binaries.Where(binary => binary.Variables is not null))
            {
                Plain(tool, binary, line[0]);
                Under(tool, binary, line[0], ["gate"]);
                foreach (var variant in variants)
                {
                    Under(tool, binary, line[0], variant);
                }
            }
        }
    }

    private static void Under(ToolContext tool, InstrBinary binary, string row, string[] variant)
    {
        var variables = Summarised(binary);
        string[] flags = [];
        if (variant[0] == "env")
        {
            var pair = variant[1].Split(' ', 2);
            variables[pair[0]] = pair[1];
        }
        else if (variant[0] == "flag")
        {
            flags = [variant[1]];
        }

        var label = $"MINOPTS {row} {binary.Label} [{string.Join(' ', variant)}]";
        try
        {
            var result = ProcessRunner.Capture(
                "valgrind", ["--tool=none", .. flags, .. binary.Command, "--repeat", row, "2"], variables);
            Print(tool, label, result.Output);
        }
        catch (ToolFailure failure)
        {
            tool.Output.WriteLine($"{label} failed: {failure.Message}");
        }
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
        var slow = lines.Count(text => text.Contains("MinOpts", StringComparison.Ordinal));
        var all = lines.Count(text => text.Contains("JIT compiled", StringComparison.Ordinal));
        tool.Output.WriteLine($"{label} {slow} of {all}");
    }
}
