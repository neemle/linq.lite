using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal sealed record LoadedArtifact(string Folder, ArtifactManifest Manifest)
{
    public string Slot => Manifest.Identity.Slot;

    public string Name => Path.GetFileName(Folder);

    public string PathOf(string name)
    {
        return Path.Join(Folder, name);
    }

    public bool Lists(string name)
    {
        return Manifest.Files.Any(f => f.Path == name);
    }

    public string? Fact(string name)
    {
        return Manifest.Facts.TryGetValue(name, out var value) ? value : null;
    }

    public static IReadOnlyList<LoadedArtifact> ReadAll(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        var files = Directory.GetFiles(directory, OracleArtifacts.Manifest, SearchOption.AllDirectories);
        return files.Order().Select(f => Read(Path.GetDirectoryName(f)!)).ToList();
    }

    private static LoadedArtifact Read(string folder)
    {
        try
        {
            var read = ManifestFiles.ReadAll<ArtifactManifest>(folder, OracleArtifacts.Manifest);
            return new LoadedArtifact(folder, read[0]);
        }
        catch (JsonException failure)
        {
            throw new ToolFailure($"the manifest in {folder} is not readable: {failure.Message}");
        }
    }
}
