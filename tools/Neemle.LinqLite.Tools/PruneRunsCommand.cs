using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Neemle.LinqLite.Tools;

internal sealed class PruneRunsCommand(
    Func<ProcessCall, ProcessResult>? run = null,
    ToolContext? context = null) : ICommand
{
    public string Name => "prune-runs";

    private TextWriter Output => (context ?? ToolContext.Process).Output;

    public int Run(string[] args)
    {
        var tool = context ?? ToolContext.Process;
        var settings = PruneSettings.Read(tool);
        var repository = Repository(tool);
        Output.WriteLine(
            $"keep: {settings.Keep} per workflow, window: {settings.Window} days, "
            + $"as of {settings.Now.ToString(PruneSettings.Stamp, CultureInfo.InvariantCulture)}");
        var listing = Gh(["api", "--paginate", $"repos/{repository}/actions/runs?per_page=100"]);
        if (listing.ExitCode != 0)
        {
            throw new ToolFailure($"{listing.Errors.TrimEnd()}\nlisting runs failed");
        }

        var results = new List<(string Outcome, WorkflowRun Run)>();
        var deleted = 0;
        var skipped = 0;
        foreach (var (verdict, item) in PrunePlan.Of(RunListing.Read(listing.Output), settings))
        {
            var outcome = Apply(verdict, item, repository, settings);
            deleted += outcome == "deleted" ? 1 : 0;
            skipped += verdict == "busy" ? 1 : 0;
            results.Add((outcome, item));
        }

        PruneSummary.Write(results, Output);
        Output.WriteLine($"deleted: {deleted}, kept running or queued: {skipped}");
        return 0;
    }

    private string Apply(string verdict, WorkflowRun item, string repository, PruneSettings settings)
    {
        if (verdict == "busy")
        {
            Output.WriteLine($"kept {item.Id} ({item.Status})");
        }

        if (verdict != "delete")
        {
            return "kept";
        }

        if (settings.DryRun)
        {
            Output.WriteLine($"would delete {item.Id} {item.Created}");
            return "deleted";
        }

        return Delete(item, repository);
    }

    private string Delete(WorkflowRun item, string repository)
    {
        var result = Gh(["api", "-X", "DELETE", $"repos/{repository}/actions/runs/{item.Id}"]);
        if (result.ExitCode == 0)
        {
            Output.WriteLine($"deleted {item.Id} {item.Created}");
            return "deleted";
        }

        var errors = (result.Output + result.Errors).TrimEnd();
        if (!errors.Contains("HTTP 404", StringComparison.Ordinal))
        {
            throw new ToolFailure($"delete {item.Id} failed: {errors}");
        }

        Output.WriteLine($"already gone {item.Id}");
        return "gone";
    }

    private string Repository(ToolContext tool)
    {
        var named = tool.Variable("GITHUB_REPOSITORY");
        return string.IsNullOrEmpty(named)
            ? Gh(["repo", "view", "--json", "nameWithOwner", "--jq", ".nameWithOwner"]).Output.Trim()
            : named;
    }

    private ProcessResult Gh(string[] arguments)
    {
        return (run ?? ProcessCalls.Run)(new ProcessCall("gh", arguments));
    }
}
