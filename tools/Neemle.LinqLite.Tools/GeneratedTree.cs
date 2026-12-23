using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class GeneratedTree
{
    private static readonly DateTimeOffset Stamp = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static IReadOnlyList<ArtifactFile> Index(string directory)
    {
        return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(directory, f).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
            .Select(f => ArtifactDigest.Describe(directory, f))
            .ToList();
    }

    public static void WriteZip(string directory, IReadOnlyList<ArtifactFile> index, string zipPath)
    {
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (var file in index)
        {
            var entry = zip.CreateEntry(file.Path, CompressionLevel.Optimal);
            entry.LastWriteTime = Stamp;
            using var target = entry.Open();
            using var source = File.OpenRead(Path.Join(directory, file.Path));
            source.CopyTo(target);
        }
    }
}
