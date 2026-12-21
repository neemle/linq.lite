using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class ShardIndexes
{
    public static int? OneCount(IReadOnlyList<ShardSpec> shards)
    {
        var counts = shards.Select(s => s.Count).Distinct().ToList();
        return counts.Count == 1 && counts[0] >= 1 ? counts[0] : null;
    }

    public static IEnumerable<string> Problems(IReadOnlyList<ShardSpec> shards, string noun)
    {
        if (OneCount(shards) is not { } count)
        {
            yield return $"the {noun}s do not agree on one {noun} count of at least 1";
            yield break;
        }

        var seen = shards.Select(s => s.Index).ToList();
        foreach (var index in Enumerable.Range(0, count).Except(seen))
        {
            yield return $"{noun} {index} of {count} is missing";
        }

        foreach (var index in seen.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key))
        {
            yield return $"{noun} {index} appears more than once";
        }

        foreach (var index in seen.Where(i => i < 0 || i >= count).Distinct())
        {
            yield return $"{noun} index {index} is outside 0 to {count - 1}";
        }
    }
}
