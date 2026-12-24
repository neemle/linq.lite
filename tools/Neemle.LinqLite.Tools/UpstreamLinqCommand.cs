using System;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class UpstreamLinqCommand : ICommand
{
    public string Name => "upstream-linq";

    public static int Execute(
        string[] args,
        string root,
        ToolContext context,
        Func<UpstreamStep, ProcessResult> run)
    {
        if (args.Length != 2)
        {
            return Refuse(context, "usage: upstream-linq <branch> <work-dir>");
        }

        if (UpstreamProfile.For(args[0]) is not { } profile)
        {
            return Refuse(context, "unknown branch; the branches are main and release/N.0 from release/10.0 on");
        }

        if (UpstreamWorkDir.Problem(args[1], root) is { } problem)
        {
            return Refuse(context, problem);
        }

        Prepare(profile, root, Path.GetFullPath(args[1]), context, run);
        return 0;
    }

    public int Run(string[] args)
    {
        return Execute(args, RepoRoot.Find(), ToolContext.Process, ProcessRunner.Capture);
    }

    private static int Refuse(ToolContext context, string message)
    {
        context.Output.WriteLine($"upstream-linq: {message}");
        return 2;
    }

    private static UpstreamTree Prepare(
        UpstreamProfile profile,
        string root,
        string work,
        ToolContext context,
        Func<UpstreamStep, ProcessResult> run)
    {
        Directory.CreateDirectory(work);
        var folder = context.Variable(UpstreamFetch.FolderVariable);
        var tree = new UpstreamFetch(profile.Branch, work, run).Tree(folder);
        context.Output.WriteLine($"dotnet/runtime {profile.Branch}: {tree.RuntimeSha}");
        context.Output.WriteLine($"dotnet/arcade {profile.Branch}: {tree.ArcadeSha}");
        var compile = UpstreamCompileList.Read(tree.Runtime);
        foreach (var item in compile.Skipped)
        {
            context.Output.WriteLine($"glue: skipped {UpstreamText.OneLine(item)}");
        }

        UpstreamGlue.Write(root, work, tree.Arcade, UpstreamPackages.For(profile, root), compile);
        return tree;
    }
}
