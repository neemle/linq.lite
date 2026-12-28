using System;
using System.Collections.Generic;
using System.IO;

namespace Neemle.LinqLite.Tools;

// Time of a chain while threads share its site: the stripes as statics and as cells, beside System.Linq. No gate.
internal sealed class OverlapCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    private const string Project = "tests/Overlap";

    private const string Assembly = "Overlap";

    public string Name => "overlap";

    private ToolContext Tool => context ?? ToolContext.Process;

    private Func<ProcessCall, ProcessResult> Processes => run ?? ProcessCalls.Run;

    private TextWriter Errors => error ?? Console.Error;

    public int Run(string[] args)
    {
        var variants = Execute(args, args.Length == 3 ? RepoRoot.Find() : "");
        StepSummary.Publish(OverlapSummary.Build(args[1], HostCpu.Read(), variants), Tool);
        return 0;
    }

    public IReadOnlyList<OverlapRun> Execute(string[] args, string root)
    {
        if (args.Length != 3 || !Path.IsPathRooted(args[2]))
        {
            throw new ToolUsage("usage: overlap <channel> <label> <absolute dir>");
        }

        return
        [
            new OverlapRun("JIT, statics", Jit(root, Path.Join(args[2], "statics"), "true")),
            new OverlapRun("JIT, cells", Jit(root, Path.Join(args[2], "cells"), "false")),
            new OverlapRun("NativeAOT, cells", Native(root, args[0], Path.Join(args[2], "native"))),
        ];
    }

    private IReadOnlyList<OverlapRow> Jit(string root, string target, string dynamicCode)
    {
        var request = new ConsumerRequest(Project, Assembly, $"{Project}-{dynamicCode}", true, target)
        {
            Arguments = [$"-p:DynamicCodeSupport={dynamicCode}"],
        };
        new ConsumerBuilder(root, Processes, Errors).Build(request);
        var result = Processes(new ProcessCall("dotnet", [Path.Join(target, "bin", Assembly + ".dll")]));
        return result.ExitCode == 0
            ? OverlapRow.Parse(result.Output)
            : throw new ToolFailure($"overlap: the program failed with exit code {result.ExitCode}: {result.Errors}");
    }

    private IReadOnlyList<OverlapRow> Native(string root, string channel, string target)
    {
        var request = DemoAotRequest.Read([channel, "on", "overlap-aot"], Tool) with
        {
            Project = Project,
            Binary = Assembly,
            Expected = "",
            Optimization = "",
            Keep = target,
        };
        new DemoAot(root, Processes, Tool.Output, Errors).Run(request);
        return OverlapRow.Parse(File.ReadAllText(Path.Join(target, "on", OracleArtifacts.Output)));
    }
}
