using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoJit(string root, Func<ProcessCall, ProcessResult> run, TextWriter output, TextWriter error)
{
    private static readonly Dictionary<string, string> Untiered = new()
    {
        ["DOTNET_TieredPGO"] = "0",
        ["DOTNET_TieredCompilation"] = "0",
        ["DOTNET_gcConcurrent"] = "0",
    };

    private static readonly (string Name, bool Enabled)[] Modes = [("off", false), ("on", true)];

    public int Run(string[] arguments, DemoJitSettings settings)
    {
        var work = Directory.CreateTempSubdirectory("demo-jit").FullName;
        try
        {
            var folder = settings.Bin ?? settings.Keep ?? work;
            foreach (var (name, enabled) in Modes)
            {
                Demo(name, enabled, folder, work, arguments, settings);
            }

            return settings.Bin is null ? Report(folder) : 0;
        }
        finally
        {
            Directory.Delete(work, true);
        }
    }

    private void Demo(
        string name, bool enabled, string folder, string work, string[] arguments, DemoJitSettings settings)
    {
        var target = Path.Join(folder, name);
        if (settings.Bin is null)
        {
            Build(name, enabled, target);
        }

        var printed = Path.Join(work, name + ".txt");
        Launch(name, Path.Join(target, "bin", "Demo.dll"), arguments, printed, settings.Errors);
        Compare(name, printed);
        output.WriteLine($"{name}: output equals expected.txt");
    }

    private void Build(string name, bool enabled, string target)
    {
        var request = new ConsumerRequest("samples/Demo", "Demo", name, enabled, target)
        {
            Arguments = [$"-p:ErrorLog={Path.Join(target, "report.sarif")}"],
        };
        var count = new ConsumerBuilder(root, run, error).Build(request);
        output.WriteLine($"{name}: {count} generated sources");
    }

    private void Launch(string name, string demo, string[] arguments, string printed, string? errors)
    {
        var call = new ProcessCall("dotnet", [demo, .. arguments])
        {
            Variables = arguments.Length > 0 ? Untiered : null,
            OutputFile = printed,
            ErrorFile = errors is null ? null : Path.Join(errors, $"jit-{name}.err"),
        };
        var result = run(call);
        error.Write(result.Errors);
        if (result.ExitCode != 0)
        {
            throw new ToolFailure($"JIT, generator {name}: the demo run failed");
        }
    }

    private void Compare(string name, string printed)
    {
        var expected = Path.Join(root, "samples", "Demo", "expected.txt");
        if (File.ReadAllBytes(printed).SequenceEqual(File.ReadAllBytes(expected)))
        {
            return;
        }

        foreach (var line in LineDifference.Of(File.ReadAllLines(printed), File.ReadAllLines(expected)))
        {
            error.WriteLine(line);
        }

        throw new ToolFailure($"{name}: output differs from expected.txt");
    }

    private int Report(string folder)
    {
        var on = Path.Join(folder, "on", "report.sarif");
        var off = Path.Join(folder, "off", "report.sarif");
        return new DemoReportCommand(output, error).Execute([on, off], root);
    }
}
