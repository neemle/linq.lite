using System;
using System.Collections.Generic;
using System.IO;

namespace Neemle.LinqLite.Tools;

// default passes no property, so the package decides; compact asks for the size-optimised System.Linq.
internal sealed class OracleAotCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    private static readonly Dictionary<string, string> Linq = new()
    {
        ["default"] = "",
        ["compact"] = "-p:UseSizeOptimizedLinq=true",
    };

    public string Name => "oracle-aot";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length is < 3 or > 4 || args[1] is not ("off" or "on" or "both") || !Linq.ContainsKey(args[2]))
        {
            throw new ToolUsage("usage: oracle-aot <channel> <off|on|both> <default|compact> [<i>/<n>]");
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
        new OracleGenerator(root, processes, tool.Output, errors).Run(args.Length == 4 ? args[3] : null, work);
        var request = DemoAotRequest.Read([args[0], args[1], "oracle-aot"], tool) with
        {
            Extra = Linq[args[2]],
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
