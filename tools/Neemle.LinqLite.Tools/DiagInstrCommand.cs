// Diagnostic only, never merged into main: the gate's own measurement of chosen rows, then costs per function.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class DiagInstrCommand(ToolContext? context = null) : ICommand
{
    public string Name => "diag-instr";

    public int Run(string[] args)
    {
        var tool = context ?? ToolContext.Process;
        var root = RepoRoot.Find();
        var binaries = Built(args[1], args[0]);
        var channel = args[0];
        var rows = Listed(root, Chosen(root, "rows", channel));
        Gate(tool, root, binaries, rows);
        var extra = Listed(root, "alt.txt");
        DiagMinOpts.List(tool, binaries, Listed(root, "minopts.txt"), extra);
        tool.Output.WriteLine("ALT " + DiagMinOpts.Named(extra));
        Gate(tool, root, DiagMinOpts.Changed(binaries, extra), rows);
        var calls = Setting(root, "profile-calls", 20000);
        foreach (var text in DiagProfile.Run(binaries, Listed(root, Chosen(root, "profile", channel)), calls))
        {
            tool.Output.WriteLine(text);
        }

        Disassemble(tool, binaries, Listed(root, Chosen(root, "disasm", channel)));
        return 0;
    }

    private static string Chosen(string root, string stem, string channel)
    {
        var own = $"{stem}-{channel}.txt";
        return File.Exists(Path.Join(root, ".github", "diag", own)) ? own : stem + ".txt";
    }

    // The same commands as the gate runs, over the build folders: they hold logs the artifact check refuses.
    private static IReadOnlyList<InstrBinary> Built(string directory, string channel) => InstrBinaries.Labels
        .Select(label => label.Split('-'))
        .Select(parts => parts[1] == "aot"
            ? new InstrBinary(
                $"{parts[0]}-aot", [Path.Join(directory, "demo-aot-" + channel, parts[0], "Demo")], null)
            : new InstrBinary(
                $"{parts[0]}-jit",
                ["dotnet", Path.Join(directory, "demo-jit-" + channel, parts[0], "bin", "Demo.dll")],
                InstrBinaries.Untiered))
        .ToList();

    internal static IReadOnlyList<string[]> Listed(string root, string name)
    {
        var path = Path.Join(root, ".github", "diag", name);
        return File.ReadAllLines(path)
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .Select(line => line.Split(' ', 2))
            .ToList();
    }

    private static int Setting(string root, string key, int missing)
    {
        var found = Listed(root, "settings.txt").FirstOrDefault(line => line[0] == key);
        return found is null ? missing : int.Parse(found[1], CultureInfo.InvariantCulture);
    }

    private static void Gate(
        ToolContext tool,
        string root,
        IReadOnlyList<InstrBinary> binaries,
        IReadOnlyList<string[]> listed)
    {
        var wanted = listed.Select(line => line[0]).ToHashSet(StringComparer.Ordinal);
        var names = ExpectedNames.Read(root).Where(wanted.Contains).ToList();
        if (names.Count == 0)
        {
            return;
        }

        var calls = Setting(root, "calls", 200000);
        var plan = new LegPlan(new ShardSpec(0, 1), names, calls);
        var work = Directory.CreateTempSubdirectory("diag-").FullName;
        var rows = InstrLegCommand.Scenarios(plan, binaries, work, tool);
        var jit = rows.Where(row => JitRule.Gated(row) && JitRule.Worse(row)).ToList();
        var aot = rows.Where(row => row.Gated && Excess(row, InstrBinaries.OnAot) > 0).ToList();
        Report(tool, InstrBinaries.OnJit, jit, calls);
        Report(tool, InstrBinaries.OnAot, aot, calls);
    }

    private static long Excess(ScenarioMeasure row, string on)
    {
        return row.NetOf(on) - row.NetOf(Off(on));
    }

    private static string Off(string on)
    {
        return on == InstrBinaries.OnAot ? InstrBinaries.OffAot : InstrBinaries.OffJit;
    }

    private static void Report(ToolContext tool, string kind, IReadOnlyList<ScenarioMeasure> worse, int calls)
    {
        tool.Output.WriteLine($"GATE {kind}: {worse.Count} rows above off");
        foreach (var row in worse.OrderByDescending(row => Excess(row, kind)))
        {
            var off = (double)row.NetOf(Off(kind)) / calls;
            var excess = (double)Excess(row, kind) / calls;
            tool.Output.WriteLine(string.Create(
                CultureInfo.InvariantCulture, $"GATE {kind} {row.Name} off {off:F1} excess {excess:F2}"));
        }
    }

    private static void Disassemble(
        ToolContext tool,
        IReadOnlyList<InstrBinary> binaries,
        IReadOnlyList<string[]> wanted)
    {
        var on = binaries.Single(binary => binary.Label == InstrBinaries.OnJit);
        foreach (var line in wanted)
        {
            tool.Output.WriteLine($"DISASM {line[0]} {line[1]}");
            var variables = new Dictionary<string, string>(InstrBinaries.Untiered)
            {
                ["DOTNET_JitDisasm"] = line[1],
            };
            var result = ProcessRunner.Capture(
                on.Command[0], [.. on.Command.Skip(1), "--repeat", line[0], "2"], variables);
            tool.Output.WriteLine(result.Output);
            tool.Output.WriteLine($"DISASM under valgrind {line[0]} {line[1]}");
            var under = ProcessRunner.Capture(
                "valgrind", ["--tool=none", .. on.Command, "--repeat", line[0], "2"], variables);
            tool.Output.WriteLine(under.Output);
        }
    }
}
