using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class OracleCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "oracle";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length > 1)
        {
            throw new ToolUsage("usage: oracle [<i>/<n>]");
        }

        var tool = context ?? ToolContext.Process;
        var kept = tool.Variable("ORACLE_OUT");
        var work = string.IsNullOrEmpty(kept) ? Directory.CreateTempSubdirectory("oracle").FullName : kept;
        Directory.CreateDirectory(work);
        try
        {
            var oracle = new OracleRun(root, run ?? ProcessCalls.Run, tool.Output, error ?? Console.Error);
            return oracle.Run(args.Length == 1 ? args[0] : null, work);
        }
        finally
        {
            if (string.IsNullOrEmpty(kept))
            {
                Directory.Delete(work, true);
            }
        }
    }
}
