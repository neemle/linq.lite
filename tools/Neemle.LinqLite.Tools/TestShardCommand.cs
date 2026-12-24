using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class TestShardCommand(ToolContext? context = null) : ICommand
{
    public string Name => "test-shard";

    public int Run(string[] args)
    {
        if (args.Length != 4)
        {
            throw new ToolFailure("usage: test-shard <channel> <test project directory> <index>/<count> <out dir>");
        }

        var tool = context ?? ToolContext.Process;
        var shard = ShardSpec.Parse(args[2]);
        var identity = new ShardIdentity(TestProject.NameOf(args[1]), args[0]);
        var executable = TestExecutable.Find(args[1]);
        var listing = TestListing.Read(executable);
        var selected = shard.Select(listing);
        var where = $"{identity.Project.Safe()} shard {args[2]} of {args[0].Safe()}";
        tool.Output.WriteLine($"{where} selects {selected.Count} of {listing.Count} test cases");
        var label = ShardFiles.Label(identity.Project, shard.Index);
        var apart = selected.Where(ShardApart.Owns).Select(c => c.Id).ToList();
        var ids = selected.Select(c => c.Id).Except(apart).ToList();
        var plan = new ShardRunPlan(executable, args[3], label, ids, ShardRun.DefaultBudget) { Apart = apart };
        using var probe = new LoadProbe();
        var run = ShardRun.Execute(plan);
        if (probe.Finish() is { } load)
        {
            tool.Output.WriteLine(load);
        }

        var manifest = ShardManifest.Of(identity, shard, listing, selected, run.Totals);
        var file = ShardFiles.Manifest(identity.Project, shard.Index);
        tool.Output.WriteLine($"wrote {ManifestFiles.Write(args[3], file, manifest).Safe()}");
        return Finish(run, ShardChecks.Run(manifest));
    }

    private static int Finish(ShardRunResult run, IReadOnlyList<string> problems)
    {
        if (run.ExitCode == 0 && problems.Count == 0)
        {
            return 0;
        }

        var lines = problems.Select(p => $"FAIL {p}").ToList();
        if (run.ExitCode != 0)
        {
            lines.Insert(0, $"FAIL the test runner exited with code {run.ExitCode}");
        }

        throw new ToolFailure(string.Join('\n', lines));
    }
}
