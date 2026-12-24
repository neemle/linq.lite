using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class ConsumerCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    TextWriter? output = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "consumer";

    public int Run(string[] args)
    {
        return Execute(args, args.Length < 5 ? "" : RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length < 5 || args[3] is not ("true" or "false"))
        {
            throw new ToolUsage("usage: consumer <project> <assembly> <name> <true|false> <out> [build args]");
        }

        var request = new ConsumerRequest(args[0], args[1], args[2], args[3] == "true", args[4])
        {
            Arguments = args[5..],
        };
        var builder = new ConsumerBuilder(root, run ?? ProcessCalls.Run, error ?? Console.Error);
        var count = builder.Build(request);
        (output ?? Console.Out).WriteLine($"{request.Name}: {count} generated sources");
        return 0;
    }
}
