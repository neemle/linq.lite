using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DemoContents
{
    public static void Check(LoadedArtifact artifact, string where, List<string> problems)
    {
        var listed = artifact.Manifest.Files.Select(f => f.Path).ToHashSet(StringComparer.Ordinal);
        var main = DemoArtifacts.MainFile(artifact.Manifest.Identity.Kind);
        if (!listed.Contains(main))
        {
            problems.Add($"{where}: the manifest does not list the binary {main}");
        }

        foreach (var file in artifact.Manifest.Files)
        {
            CheckFile(artifact, where, file, problems);
        }

        foreach (var name in Present(artifact.Folder).Where(n => !listed.Contains(n)))
        {
            problems.Add($"{where}: {name.Safe()} is in the artifact and the manifest does not list it");
        }
    }

    private static void CheckFile(LoadedArtifact artifact, string where, ArtifactFile file, List<string> problems)
    {
        var path = artifact.PathOf(file.Path);
        if (!Inside(file.Path))
        {
            problems.Add($"{where}: the manifest lists {file.Path.Safe()}, which is not a path inside the artifact");
        }
        else if (!File.Exists(path))
        {
            problems.Add($"{where}: {file.Path.Safe()} is listed in the manifest and missing");
        }
        else if (new FileInfo(path).Length != file.Bytes)
        {
            var size = new FileInfo(path).Length;
            var name = file.Path.Safe();
            problems.Add($"digest mismatch: {where}: {name} has {size} bytes, the manifest records {file.Bytes}");
        }
        else if (!string.Equals(ArtifactDigest.Sha256(path), file.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"digest mismatch: {where}: {file.Path.Safe()} has other content than the manifest records");
        }
    }

    private static bool Inside(string path)
    {
        var segments = path.Split('/');
        return !Path.IsPathRooted(path) && !path.Contains('\\') && !segments.Any(s => s is "" or "." or "..");
    }

    private static IEnumerable<string> Present(string folder)
    {
        var files = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories);
        var names = files.Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'));
        return names.Where(n => n != OracleArtifacts.Manifest);
    }
}
