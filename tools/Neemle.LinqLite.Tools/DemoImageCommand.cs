using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite.Tools;

internal sealed class DemoImageCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "demo-image";

    public int Run(string[] args)
    {
        return Execute(args, Directory.GetCurrentDirectory(), "/out", RuntimeInformation.OSArchitecture);
    }

    public int Execute(string[] args, string source, string folder, Architecture architecture)
    {
        if (args.Length != 1 || args[0] is not ("restore" or "publish"))
        {
            throw new ToolUsage("usage: demo-image <restore|publish>");
        }

        var tool = context ?? ToolContext.Process;
        var request = DemoImageRequest.Read(source, folder, architecture, tool);
        var image = new DemoImage(request, run ?? ProcessCalls.Run, tool.Output, error ?? Console.Error);
        return args[0] == "restore" ? image.Restore() : image.Publish();
    }
}
