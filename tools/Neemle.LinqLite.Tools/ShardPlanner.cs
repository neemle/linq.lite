using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ShardPlanner
{
    public static IReadOnlyList<PlanShard> Plan(IReadOnlyList<TrxCase> cases, double ratio, int count)
    {
        var buckets = cases.GroupBy(c => Fnv1a64.Bucket(c.Name, count)).ToDictionary(g => g.Key, g => g.ToList());
        return Enumerable.Range(0, count)
            .Select(index => Shard(buckets.GetValueOrDefault(index) ?? [], ratio))
            .ToList();
    }

    public static double Ratio(IReadOnlyList<TrxRun> runs)
    {
        var durations = runs.SelectMany(r => r.Cases).Sum(c => c.Duration.TotalSeconds);
        var wall = runs.Sum(r => r.Wall.TotalSeconds);
        return wall > 0 && durations > 0
            ? durations / wall
            : throw new ToolFailure("the TRX files hold no case duration or no runner wall time");
    }

    private static PlanShard Shard(IReadOnlyList<TrxCase> cases, double ratio)
    {
        var sum = TimeSpan.FromSeconds(cases.Sum(c => c.Duration.TotalSeconds));
        var chains = cases.GroupBy(c => c.Class)
            .Select(g => (Name: g.Key, Time: TimeSpan.FromSeconds(g.Sum(c => c.Duration.TotalSeconds))))
            .OrderByDescending(c => c.Time)
            .ToList();
        var chain = chains.Count == 0 ? (Name: string.Empty, Time: TimeSpan.Zero) : chains[0];
        var predicted = TimeSpan.FromSeconds(Math.Max(chain.Time.TotalSeconds, sum.TotalSeconds / ratio));
        return new PlanShard(cases.Count, sum, chain.Time, chain.Name, predicted);
    }
}
