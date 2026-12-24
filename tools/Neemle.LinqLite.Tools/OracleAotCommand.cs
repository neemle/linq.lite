using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class OracleAotCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "oracle-aot";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length is < 2 or > 3 || args[1] is not ("off" or "on" or "both"))
        {
            throw new ToolUsage("usage: oracle-aot <channel> <mode> [<i>/<n>]");
        }

        var tool = context ?? ToolContext.Process;
        var kept = tool.Variable("ORACLE_AOT_OUT");
        var work = string.IsNullOrEmpty(kept) ? Directory.CreateTempSubdirectory("oracle-aot").FullName : kept;
        Directory.CreateDirectory(work);
        try
        {
            return Build(args, root, work, tool);
        }
        finally
        {
            if (string.IsNullOrEmpty(kept))
            {
                Directory.Delete(work, true);
            }
        }
    }

    private int Build(string[] args, string root, string work, ToolContext tool)
    {
        var processes = run ?? ProcessCalls.Run;
        var errors = error ?? Console.Error;
        new OracleGenerator(root, processes, tool.Output, errors).Run(args.Length == 3 ? args[2] : null, work);
        var request = DemoAotRequest.Read([args[0], args[1], "oracle-aot"], tool) with
        {
            Extra = "-p:UseSizeOptimizedLinq=false",
            Project = "tests/Oracle/Run",
            Binary = "Run",
            Expected = "",
            Keep = work,
            Generated = work,
            Log = Path.Join(work, "aot.log"),
        };
        return new DemoAot(root, processes, tool.Output, errors).Run(request);
    }
}
