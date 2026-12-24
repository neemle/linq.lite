using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoAotCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "demo-aot";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length == 0 || args.Length > 1 && args[1] is not ("off" or "on" or "both"))
        {
            throw new ToolUsage("usage: demo-aot <channel> [off|on|both] [name] [run args]");
        }

        var tool = context ?? ToolContext.Process;
        var demo = new DemoAot(root, run ?? ProcessCalls.Run, tool.Output, error ?? Console.Error);
        return demo.Run(DemoAotRequest.Read(args, tool));
    }
}
