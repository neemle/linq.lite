using System.Globalization;

namespace Neemle.LinqLite.Tools;

internal static class ShardFiles
{
    public const string ManifestPattern = "shard-*.json";

    public static string Label(string project, int index)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{project}-{index}");
    }

    public static string Manifest(string project, int index)
    {
        return $"shard-{Label(project, index)}.json";
    }
}
