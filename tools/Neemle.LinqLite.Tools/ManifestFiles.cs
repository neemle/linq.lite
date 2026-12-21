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
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"leg-{manifest.Index}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(manifest, Options));
        return path;
    }

    public static IReadOnlyList<LegManifest> ReadAll(string directory)
    {
        var files = Directory.GetFiles(directory, "leg-*.json").Order().ToList();
        return files.Select(Read).ToList();
    }

    private static LegManifest Read(string path)
    {
        return JsonSerializer.Deserialize<LegManifest>(File.ReadAllText(path), Options)
            ?? throw new ToolFailure($"{path} holds no manifest");
    }
}
