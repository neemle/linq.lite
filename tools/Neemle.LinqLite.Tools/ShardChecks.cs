using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ShardChecks
{
    public static IReadOnlyList<string> Problems(IReadOnlyList<ShardManifest> shards)
    {
        if (shards.Count == 0)
        {
            return ["no shard manifest was found"];
        }

        var specs = shards.Select(s => s.Shard).ToList();
        return
        [
            .. ShardIndexes.Problems(specs, "shard"),
            .. Listing(shards),
            .. shards.SelectMany(Run),
            .. Sum(shards),
            .. Names(shards),
        ];
    }

    public static IReadOnlyList<string> Run(ShardManifest shard)
    {
        var problems = new List<string>();
        if (shard.Selected == 0)
        {
            problems.Add($"shard {shard.Index} selected no test case");
        }

        if (shard.Selected != shard.Totals.Total)
        {
            problems.Add($"shard {shard.Index} selected {shard.Selected} test cases and ran {shard.Totals.Total}");
        }

        if (!shard.Totals.Clean)
        {
            problems.Add($"shard {shard.Index} ended with {Counters(shard.Totals)}");
        }

        return problems;
    }

    private static string Counters(RunTotals totals)
    {
        return $"{totals.Errors} errors, {totals.Failed} failed, {totals.Skipped} skipped, {totals.NotRun} not run";
    }

    private static IEnumerable<string> Listing(IReadOnlyList<ShardManifest> shards)
    {
        if (shards.Select(s => s.Digest).Distinct().Count() != 1)
        {
            yield return "the shards did not see the same test listing (their digests differ)";
        }

        if (shards.Select(s => s.Listed).Distinct().Count() != 1)
        {
            yield return "the shards listed different numbers of test cases";
        }
    }

    private static IEnumerable<string> Sum(IReadOnlyList<ShardManifest> shards)
    {
        var listed = shards.Select(s => s.Listed).Distinct().ToList();
        var run = shards.Sum(s => s.Totals.Total);
        if (listed.Count == 1 && listed[0] != run)
        {
            yield return $"the shards ran {run} test cases and the listing holds {listed[0]}";
        }
    }

    private static IEnumerable<string> Names(IReadOnlyList<ShardManifest> shards)
    {
        var listed = shards.Select(s => s.Listing.Names).Distinct().ToList();
        if (listed.Count != 1)
        {
            yield return "the shards did not see the same test names (their name digests differ)";
        }

        var digests = shards.SelectMany(s => new[] { s.Listing.Names, s.Selection.Names });
        if (!digests.All(NameDigest.IsValid))
        {
            yield return "a shard holds a name digest that is not 64 hexadecimal digits";
            yield break;
        }

        if (listed.Count == 1 && NameDigest.Sum(shards.Select(s => s.Selection.Names)) != listed[0])
        {
            yield return "the names the shards selected do not add up to the names listed";
        }
    }
}
