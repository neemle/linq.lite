using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

// Builds tests/Startup with 1, 10 and 100 sites that are never called, for each arm of the stage, then counts them.
internal sealed class StartupCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null,
    ICommand? compare = null) : ICommand
{
    private const string Project = "tests/Startup";

    private const string Binary = "Startup";

    private readonly Func<ProcessCall, ProcessResult> _run = run ?? ProcessCalls.Run;

    private readonly ToolContext _context = context ?? ToolContext.Process;

    private readonly TextWriter _error = error ?? Console.Error;

    public string Name => "startup";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 4 || args[1] is not ("jit" or "aot") || !Path.IsPathRooted(args[3]))
        {
            throw new ToolUsage("usage: startup <channel> <jit|aot> <label> <absolute dir>");
        }

        StartupSources.Write(Path.Join(root, Project));
        foreach (var sites in StartupArm.Counts)
        {
            foreach (var arm in StartupArm.All)
            {
                Build(args, root, arm, arm.Program(sites));
            }
        }

        return (compare ?? new StartupCompareCommand(_context)).Run([args[2], args[1], args[3]]);
    }

    private void Build(string[] args, string root, StartupArm arm, string program)
    {
        var property = "-p:StartupProgram=" + program;
        var folder = Path.Join(args[3], program);
        if (args[1] == "aot")
        {
            var request = DemoAotRequest.Read([args[0], arm.Mode, "startup-aot"], _context) with
            {
                Project = Project,
                Binary = Binary,
                Expected = "",
                Extra = property,
                Keep = folder,
            };
            new DemoAot(root, _run, _context.Output, _error).Run(request);
            return;
        }

        var consumer = new ConsumerRequest(
            Project, Binary, $"{program}-{arm.Mode}", arm.Mode == "on", Path.Join(folder, arm.Mode))
        {
            Arguments = [property],
        };
        var count = new ConsumerBuilder(root, _run, _error).Build(consumer);
        _context.Output.WriteLine($"{consumer.Name}: {count} generated sources");
    }
}
