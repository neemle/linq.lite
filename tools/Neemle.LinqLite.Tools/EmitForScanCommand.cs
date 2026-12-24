using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class EmitForScanCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    TextWriter? output = null,
    TextWriter? error = null) : ICommand
{
    public string Name => "emit-for-scan";

    public int Run(string[] args)
    {
        return Execute(args, args.Length == 1 ? RepoRoot.Find() : "");
    }

    public int Execute(string[] args, string root)
    {
        if (args.Length != 1)
        {
            throw new ToolUsage("usage: emit-for-scan <work dir>");
        }

        var processes = run ?? ProcessCalls.Run;
        Pack(processes, root);
        ProcessCalls.Require(processes, "git", "-C", root, "clean", "-q", "-X", "-d", "-f", "src");
        var work = Path.GetFullPath(args[0]);
        var request = new ConsumerRequest("samples/Demo", "Demo", "on", true, work);
        var count = new ConsumerBuilder(root, processes, error ?? Console.Error).Build(request);
        (output ?? Console.Out).WriteLine($"on: {count} generated sources");
        Copy(Path.Join(work, "gen"), Path.Join(root, "emitted"));
        return 0;
    }

    private static void Pack(Func<ProcessCall, ProcessResult> processes, string root)
    {
        ProcessCalls.Require(
            processes,
            "dotnet",
            "pack", Path.Join(root, "src", "Package"), "-c", "Release", "-warnaserror",
            "-o", Path.Join(root, "artifacts"));
    }

    private static void Copy(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Join(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target, true);
        }
    }
}
