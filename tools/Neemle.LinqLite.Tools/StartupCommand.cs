using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The start-up stage in one call: it writes the programs, builds every arm for JIT or NativeAOT and compares them.
internal sealed class StartupCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null) : ICommand
{
    private const string Project = "tests/Startup";

    private const string Assembly = "Startup";

    private const string Native = "aot";

    private const string Map = "-p:IlcGenerateMapFile=true";

    public string Name => "startup";

    private ToolContext Tool => context ?? ToolContext.Process;

    private Func<ProcessCall, ProcessResult> Processes => run ?? ProcessCalls.Run;

    private TextWriter Errors => error ?? Console.Error;

    public int Run(string[] args)
    {
        Execute(args, args.Length == 4 ? RepoRoot.Find() : "");
        return new StartupCompareCommand(Tool).Run([args[2], args[1], args[3]]);
    }

    public void Execute(string[] args, string root)
    {
        if (args.Length != 4 || args[1] is not ("jit" or Native) || !Path.IsPathRooted(args[3]))
        {
            throw new ToolUsage("usage: startup <channel> <jit|aot> <label> <absolute dir>");
        }

        StartupSources.Write(Path.Join(root, Project));
        var programs = StartupArm.All.SelectMany(
            arm => StartupArm.Counts.Select(sites => (Name: arm.Program(sites), arm.Mode)));
        foreach (var program in programs)
        {
            if (args[1] == Native)
            {
                Published(root, args[0], args[3], program.Name, program.Mode);
            }
            else
            {
                Built(root, args[3], program.Name, program.Mode);
            }
        }
    }

    private static string Chosen(string program)
    {
        return $"-p:StartupProgram={program}";
    }

    private void Built(string root, string directory, string program, string mode)
    {
        var target = Path.Join(directory, program, mode);
        var request = new ConsumerRequest(Project, Assembly, $"{program}-{mode}", mode == "on", target)
        {
            Arguments = [Chosen(program)],
        };
        new ConsumerBuilder(root, Processes, Errors).Build(request);
    }

    private void Published(string root, string channel, string directory, string program, string mode)
    {
        var read = DemoAotRequest.Read([channel, mode, "startup-aot"], Tool);
        IEnumerable<string> extra = [read.Extra, Chosen(program), Map];
        var request = read with
        {
            Extra = string.Join(' ', extra.Where(part => part.Length > 0)),
            Project = Project,
            Binary = Assembly,
            Expected = "",
            Keep = Path.Join(directory, program),
        };
        new DemoAot(root, Processes, Tool.Output, Errors).Run(request);
    }
}
