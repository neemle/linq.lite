using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class ManifestFiles
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string Write(string directory, LegManifest manifest)
    {
        return Write(directory, $"leg-{manifest.Index}.json", manifest);
    }

    public static IReadOnlyList<LegManifest> ReadAll(string directory)
    {
        return ReadAll<LegManifest>(directory, "leg-*.json");
    }

    public static string Write<T>(string directory, string fileName, T manifest)
    {
        Directory.CreateDirectory(directory);
        var path = Path.IsPathRooted(fileName) ? fileName : Path.Join(directory, fileName);
        File.WriteAllText(path, JsonSerializer.Serialize(manifest, Options));
        return path;
    }

    public static IReadOnlyList<T> ReadAll<T>(string directory, string pattern)
    {
        var files = Directory.GetFiles(directory, pattern).Order().ToList();
        return files.Select(Read<T>).ToList();
    }

    private static T Read<T>(string path)
    {
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)
            ?? throw new ToolFailure($"{path} holds no manifest");
    }
}
