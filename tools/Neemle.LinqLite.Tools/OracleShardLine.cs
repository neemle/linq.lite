using System;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OracleShardLine
{
    private const string Marker = "shard: ";

    public static ShardSpec Whole { get; } = new(0, 1);

    public static string Text(ShardSpec shard)
    {
        return $"{shard.Index}/{shard.Count}";
    }

    public static string Of(ShardSpec shard)
    {
        return Marker + Text(shard);
    }

    public static ShardSpec? Read(string generatorOutput)
    {
        var lines = generatorOutput.Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .Where(l => l.StartsWith(Marker, StringComparison.Ordinal))
            .ToList();
        if (lines.Count > 1)
        {
            throw new ToolFailure($"the generator output holds {lines.Count} shard lines");
        }

        return lines.Count == 0 ? null : ShardSpec.Parse(lines[0][Marker.Length..]);
    }

    public static string Prefix(int index, int count)
    {
        return count == 1 ? string.Empty : $"shard {index}/{count}: ";
    }
}
