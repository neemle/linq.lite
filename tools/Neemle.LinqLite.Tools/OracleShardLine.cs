using System;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class OracleShardLine
{
    private const string Marker = "shard: ";

    private const string WholeMarker = "whole: ";

    public static ShardSpec Whole { get; } = new(0, 1);

    public static string Text(ShardSpec shard)
    {
        return $"{shard.Index}/{shard.Count}";
    }

    public static string Of(ShardSpec shard)
    {
        return Marker + Text(shard);
    }

    public static string WholeRecords(long records)
    {
        return WholeMarker + records.ToString(CultureInfo.InvariantCulture);
    }

    public static long ReadWholeRecords(string generatorOutput)
    {
        var lines = generatorOutput.Split('\n')
            .Select(l => l.TrimEnd('\r'))
            .Where(l => l.StartsWith(WholeMarker, StringComparison.Ordinal))
            .ToList();
        return lines.Count == 1
            && long.TryParse(lines[0][WholeMarker.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var n)
                ? n
                : throw new ToolFailure("the generator output holds no one line of the records of the whole set");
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
