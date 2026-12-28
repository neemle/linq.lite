using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;

namespace Neemle.LinqLite.Tools;

internal static class SavedImage
{
    public static void Extract(string archive, string folder, string file)
    {
        Directory.CreateDirectory(folder);
        TarFile.ExtractToDirectory(archive, folder, true);
        using var manifest = JsonDocument.Parse(File.ReadAllBytes(Path.Join(folder, "manifest.json")));
        var layers = manifest.RootElement[0].GetProperty("Layers").EnumerateArray()
            .Select(layer => layer.GetString()!)
            .ToList();
        if (layers.Count != 1)
        {
            throw new ToolFailure($"image holds {layers.Count} layers, expected 1");
        }

        var names = Entries(Path.Join(folder, layers[0]), file);
        if (names.Count != 1)
        {
            throw new ToolFailure($"image holds {names.Count} files, expected 1");
        }

        if (!File.Exists(file))
        {
            throw new ToolFailure($"image holds {names[0]}, expected app");
        }
    }

    private static List<string> Entries(string layer, string file)
    {
        using var stream = Open(layer);
        using var reader = new TarReader(stream);
        var names = new List<string>();
        while (reader.GetNextEntry() is { } entry)
        {
            if (entry.EntryType == TarEntryType.Directory)
            {
                continue;
            }

            names.Add(entry.Name);
            if (entry.Name == "app" && entry.DataStream is not null)
            {
                entry.ExtractToFile(file, true);
            }
        }

        return names;
    }

    private static Stream Open(string layer)
    {
        var stream = File.OpenRead(layer);
        var compressed = stream.ReadByte() == 0x1f && stream.ReadByte() == 0x8b;
        stream.Position = 0;
        return compressed ? new GZipStream(stream, CompressionMode.Decompress) : stream;
    }
}
