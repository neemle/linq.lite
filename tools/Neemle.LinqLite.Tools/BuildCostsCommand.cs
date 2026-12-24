using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class BuildCostsCommand : ICommand
{
    private const string Prefix = "Neemle.LinqLite.";

    public string Name => "build-costs";

    public int Run(string[] args)
    {
        if (args.Length != 1 || !Path.IsPathRooted(args[0]))
        {
            throw new ToolUsage("usage: build-costs <absolute output folder>");
        }

        var root = RepoRoot.Find();
        var nupkg = Directory.GetFiles(Path.Join(root, "artifacts"), "*.nupkg").Single();
        var version = Path.GetFileNameWithoutExtension(nupkg)[Prefix.Length..];
        var measure = new BuildCostMeasure(ProcessCalls.Run, Path.Join(args[0], "packages"));
        var rows = new List<BuildCostRow>();
        foreach (var name in new[] { "Demo", "Plain" })
        {
            var project = BuildCostProjects.Write(root, args[0], name, version);
            rows.Add(measure.Row(project, true));
            rows.Add(measure.Row(BuildCostProjects.Write(root, args[0], name, version), false));
        }

        StepSummary.Publish(BuildCostTable.Render(rows, new FileInfo(nupkg).Length, TaskBytes(nupkg)) + Origin());
        var problems = BuildCostTable.Problems(rows).ToList();
        problems.ForEach(Console.Error.WriteLine);
        return problems.Count == 0 ? 0 : 1;
    }

    // The run and the SDK the figures come from.
    private static string Origin()
    {
        var sdk = ProcessCalls.Run(new ProcessCall("dotnet", ["--version"])).Output.Trim();
        var run = ToolContext.Process.Variable("GITHUB_RUN_ID") ?? "none";
        return $"Run {run}, SDK {sdk}.\n";
    }

    private static long TaskBytes(string nupkg)
    {
        using var archive = ZipFile.OpenRead(nupkg);
        return archive.GetEntry("tasks/netstandard2.0/Neemle.LinqLite.Build.dll")?.Length
            ?? throw new ToolFailure("build-costs: the package has no task assembly");
    }
}
