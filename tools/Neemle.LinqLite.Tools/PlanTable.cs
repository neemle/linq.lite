using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Neemle.LinqLite.Tools;

internal static class PlanTable
{
    public static string Head(IReadOnlyList<TrxRun> runs, double ratio)
    {
        var cases = runs.Sum(r => r.Cases.Count);
        var durations = TimeSpan.FromSeconds(runs.SelectMany(r => r.Cases).Sum(c => c.Duration.TotalSeconds));
        var wall = TimeSpan.FromSeconds(runs.Sum(r => r.Wall.TotalSeconds));
        return Line($"{runs.Count} TRX files, {cases} test cases, durations {Minutes(durations)} min over "
            + $"{Minutes(wall)} min of runner wall time, ratio {ratio.ToString("F2", CultureInfo.InvariantCulture)}");
    }

    public static string Count(int count, IReadOnlyList<PlanShard> shards)
    {
        var text = new StringBuilder(Line($"count {count}"));
        for (var index = 0; index < shards.Count; index++)
        {
            text.Append(Shard(index, shards[index]));
        }

        var slowest = shards.Max(s => s.Predicted);
        text.Append(Line($"  slowest predicted shard {Minutes(slowest)} min"));
        return text.ToString();
    }

    private static string Shard(int index, PlanShard shard)
    {
        return Line($"  shard {index}: {shard.Cases} cases, sum {Minutes(shard.Sum)} min, "
            + $"longest class {Minutes(shard.Chain)} min ({shard.ChainClass.Safe()}), "
            + $"predicted {Minutes(shard.Predicted)} min");
    }

    private static string Minutes(TimeSpan time)
    {
        return time.TotalMinutes.ToString("F1", CultureInfo.InvariantCulture);
    }

    private static string Line(string text)
    {
        return text + "\n";
    }
}
