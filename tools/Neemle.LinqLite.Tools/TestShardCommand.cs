using System;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class TestShardCommand : ICommand
{
    public string Name => "test-shard";

    public int Run(string[] args)
    {
        if (args.Length != 3)
        {
            throw new ToolFailure("usage: test-shard <test project directory> <index>/<count> <out dir>");
        }

        var shard = ShardSpec.Parse(args[1]);
        var executable = TestExecutable.Find(args[0]);
        var listing = TestListing.Read(executable);
        var selected = listing.Where(c => shard.Owns(c.DisplayName)).ToList();
        Console.WriteLine($"shard {args[1]} selects {selected.Count} of {listing.Count} test cases");
        var ids = selected.Select(c => c.Id).ToList();
        var label = shard.Index.ToString(CultureInfo.InvariantCulture);
        var run = ShardRun.Execute(new ShardRunPlan(executable, args[2], label, ids, ShardRun.DefaultBudget));
        var manifest = new ShardManifest(shard, listing.Count, ListingDigest.Of(listing), selected.Count, run.Totals);
        Console.WriteLine($"wrote {ManifestFiles.Write(args[2], $"shard-{shard.Index}.json", manifest)}");
        var problems = ShardChecks.Run(manifest);
        problems.ToList().ForEach(p => Console.Error.WriteLine($"FAIL {p}"));
        return run.ExitCode == 0 && problems.Count == 0 ? 0 : 1;
    }
}
