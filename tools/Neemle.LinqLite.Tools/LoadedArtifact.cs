using System;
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

    private static string? Invalid(ArtifactManifest manifest)
    {
        if (!IsComplete(manifest.Identity))
        {
            return "the identity is missing or lacks the kind, the channel, the mode or the commit";
        }

        if (manifest.Facts is null || manifest.Facts.Values.Any(v => v is null))
        {
            return "the facts are missing or a fact has no value";
        }

        var files = manifest.Files;
        return files is null || files.Any(f => f is null || f.Path is null || f.Sha256 is null)
            ? "the file list is missing or an entry has no path or no digest"
            : null;
    }

    private static bool IsComplete(ArtifactIdentity? identity)
    {
        var fields = new[] { identity?.Kind, identity?.Channel, identity?.Mode, identity?.Commit };
        return fields.All(f => f is not null);
    }

    private static LoadedArtifact Read(string folder)
    {
        ArtifactManifest manifest;
        try
        {
            manifest = ManifestFiles.ReadAll<ArtifactManifest>(folder, OracleArtifacts.Manifest)[0];
        }
        catch (Exception failure) when (failure is JsonException or ToolFailure or IOException
            or UnauthorizedAccessException)
        {
            throw new ToolFailure($"the manifest in {folder.Safe()} is not readable: {failure.Message.Safe()}");
        }

        var invalid = Invalid(manifest);
        return invalid is null
            ? new LoadedArtifact(folder, manifest)
            : throw new ToolFailure($"the manifest in {folder.Safe()} is not valid: {invalid}");
    }
}
