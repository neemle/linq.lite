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

        return UpstreamPackageFile.Version(root) is { } package
            ? new UpstreamMeasure(profile, root, Path.GetFullPath(args[1]), context, run).Run(package)
            : Refuse(context, $"artifacts must hold exactly one nupkg, {UpstreamPackageFile.Expected(root)}");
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
}
