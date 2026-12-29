using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoJitCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "demo-jit";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        var tool = context ?? ToolContext.Process;
        var demo = new DemoJit(root, run ?? ProcessCalls.Run, tool.Output, error ?? Console.Error);
        return demo.Run(args, DemoJitSettings.Read(tool));
    }
}
