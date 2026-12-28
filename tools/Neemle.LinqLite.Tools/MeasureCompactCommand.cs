using System;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The NativeAOT demo pair with the compact System.Linq: generator on takes no more bytes and instructions than off.
internal sealed class MeasureCompactCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null,
    Func<string[], int>? instructions = null) : ICommand
{
    public string Name => "measure-compact";

    private TextWriter Errors => error ?? Console.Error;

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 2)
        {
            throw new ToolUsage("usage: measure-compact <channel> <dir>");
        }

        var tool = context ?? ToolContext.Process;
        var folder = Path.GetFullPath(args[1]);
        Build(args[0], root, folder, tool);
        Same(folder);
        var demo = new NativeDemo(run ?? ProcessCalls.Run, Errors);
        var rows = new CompactRuns(folder, ExpectedNames.Read(root), demo).Rows();
        var listed = CompactTable.NotStrictlyBetter(args[0], rows, tool.Variable("RUNNER_ARCH"));
        StepSummary.Publish(CompactTable.Markdown(args[0], rows) + listed, tool);
        var failures = CompactTable.Failures(rows).ToList();
        failures.ForEach(Errors.WriteLine);
        return failures.Count == 0 ? Instructions(args[0], folder, tool) : 1;
    }

    private void Build(string channel, string root, string folder, ToolContext tool)
    {
        var request = DemoAotRequest.Read([channel, "both", "demo-compact"], tool) with
        {
            Extra = "-p:UseSizeOptimizedLinq=true",
            Expected = "",
            Keep = folder,
        };
        new DemoAot(root, run ?? ProcessCalls.Run, tool.Output, Errors).Run(request);
    }

    private void Same(string folder)
    {
        var off = Path.Join(folder, OracleArtifacts.Off, OracleArtifacts.Output);
        var on = Path.Join(folder, OracleArtifacts.On, OracleArtifacts.Output);
        if (File.ReadAllBytes(off).SequenceEqual(File.ReadAllBytes(on)))
        {
            return;
        }

        foreach (var line in LineDifference.Of(File.ReadAllLines(off), File.ReadAllLines(on)))
        {
            Errors.WriteLine(line);
        }

        throw new ToolFailure("compact: on differs from off");
    }

    private int Instructions(string channel, string folder, ToolContext tool)
    {
        var measure = instructions ?? new InstrCompactCommand(tool).Run;
        return measure(
            [
                channel,
                Path.Join(folder, OracleArtifacts.Off, "Demo"),
                Path.Join(folder, OracleArtifacts.On, "Demo"),
            ]);
    }
}
