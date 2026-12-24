using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Neemle.LinqLite.Tools;

// Builds samples/Stack with the generator off and on, in JIT and static NativeAOT, and compares every row's stack.
internal sealed class MeasureStackCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null,
    TextWriter? error = null,
    ICommand? compare = null) : ICommand
{
    private const string Project = "samples/Stack";

    private const string Binary = "Stack";

    private readonly Func<ProcessCall, ProcessResult> _run = run ?? ProcessCalls.Run;

    private readonly ToolContext _context = context ?? ToolContext.Process;

    private readonly TextWriter _error = error ?? Console.Error;

    public string Name => "measure-stack";

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find());
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 2 || !Path.IsPathRooted(args[1]))
        {
            throw new ToolUsage("usage: measure-stack <channel> <absolute empty dir>");
        }

        var off = Managed(root, args[1], false);
        var on = Managed(root, args[1], true);
        var native = Path.Join(args[1], "aot");
        var request = DemoAotRequest.Read([args[0], "both", "stack-aot"], _context) with
        {
            Project = Project,
            Binary = Binary,
            Expected = "",
            Keep = native,
        };
        new DemoAot(root, _run, _context.Output, _error).Run(request);
        var label = $"{RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant()}, {args[0]}";
        return (compare ?? new StackCompareCommand(_context)).Run(
            [label, off, on, Path.Join(native, "off", Binary), Path.Join(native, "on", Binary)]);
    }

    private string Managed(string root, string folder, bool enabled)
    {
        var mode = enabled ? "on" : "off";
        var output = Path.Join(folder, "jit", mode);
        var count = new ConsumerBuilder(root, _run, _error)
            .Build(new ConsumerRequest(Project, Binary, mode, enabled, output));
        _context.Output.WriteLine($"{mode}: {count} generated sources");
        return Path.Join(output, "bin", Binary + ".dll");
    }
}
