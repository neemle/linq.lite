using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class MeasureAllocCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null,
    Func<string, string, ToolContext, IReadOnlyList<VerifiedBinary>>? verify = null) : ICommand
{
    public string Name => "measure-alloc";

    private TextWriter Errors => error ?? Console.Error;

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 2)
        {
            throw new ToolUsage("usage: measure-alloc <channel> <dir>");
        }

        var work = Directory.CreateTempSubdirectory("measure-alloc").FullName;
        try
        {
            return Measure(args[0], args[1], root, work);
        }
        finally
        {
            Directory.Delete(work, true);
        }
    }

    private static IReadOnlyList<VerifiedBinary> Verified(string directory, string channel, ToolContext tool)
    {
        return DemoVerifier.Verify(directory, channel, DemoCommit.Read(tool));
    }

    private int Measure(string channel, string folder, string root, string work)
    {
        var tool = context ?? ToolContext.Process;
        var names = File.ReadAllLines(Path.Join(root, "samples", "Demo", "expected.txt"))
            .Select(line => line.Split(':')[0])
            .ToList();
        var binaries = (verify ?? Verified)(folder, channel, tool);
        foreach (var binary in binaries)
        {
            tool.Output.WriteLine($"verified {binary.Label} {binary.Bytes} bytes {binary.Path.Safe()}");
        }

        var errors = Directory.CreateDirectory(Path.Join(work, "err")).FullName;
        Jit(root, Path.Join(folder, $"demo-jit-{channel}"), errors);
        Aot(Path.Join(folder, $"demo-aot-{channel}"), errors);
        new GcModeCheckCommand().Run([errors]);

        var runs = new AllocRuns(errors, names);
        var rows = runs.Rows();
        StepSummary.Publish(AllocTable.Markdown(channel, rows, binaries, runs.Context), tool);
        var failures = AllocTable.Failures(rows).ToList();
        failures.ForEach(Errors.WriteLine);
        return failures.Count == 0 ? 0 : 1;
    }

    private void Jit(string root, string binaries, string errors)
    {
        var demo = new DemoJit(root, run ?? ProcessCalls.Run, TextWriter.Null, Errors);
        try
        {
            demo.Run(["--measure"], new DemoJitSettings(binaries, null, errors));
        }
        catch (ToolFailure)
        {
            foreach (var file in Directory.GetFiles(errors, "jit-*.err").Order(StringComparer.Ordinal))
            {
                Errors.Write(File.ReadAllText(file));
            }

            throw;
        }
    }

    private void Aot(string binaries, string errors)
    {
        foreach (var mode in new[] { "off", "on" })
        {
            var binary = Path.GetFullPath(Path.Join(binaries, mode, "Demo"));
            var standard = Path.Join(errors, $"aot-{mode}.err");
            var call = new ProcessCall(binary, ["--measure"])
            {
                ClearVariables = true,
                Variables = new Dictionary<string, string> { ["DOTNET_gcConcurrent"] = "0" },
                ErrorFile = standard,
            };
            if ((run ?? ProcessCalls.Run)(call).ExitCode != 0)
            {
                Errors.Write(File.Exists(standard) ? File.ReadAllText(standard) : "");
                throw new ToolFailure($"NativeAOT, generator {mode}: the demo run failed");
            }
        }
    }
}
