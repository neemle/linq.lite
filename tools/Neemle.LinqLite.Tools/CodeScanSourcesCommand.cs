using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class CodeScanSourcesCommand(ToolContext? context = null) : ICommand
{
    public string Name => "code-scan-sources";

    public int Run(string[] args)
    {
        if (args.Length != 2)
        {
            throw new ToolFailure("usage: code-scan-sources <database dir> <sources dir>");
        }

        var (database, sources) = (args[0], args[1]);
        var files = Directory.Exists(sources)
            ? Directory.GetFiles(sources, "*.cs", SearchOption.AllDirectories)
            : [];
        if (files.Length == 0)
        {
            throw new ToolFailure(
                $"no .cs file under {sources.Safe()}, so nothing shows that emitted code was scanned");
        }

        RequireAll(Path.Combine(database, "src.zip"), files);
        var output = (context ?? ToolContext.Process).Output;
        output.WriteLine($"all {files.Length} .cs files of {sources.Safe()} are in the database source archive");
        return 0;
    }

    private static void RequireAll(string archive, string[] files)
    {
        if (!File.Exists(archive))
        {
            throw new ToolFailure($"the source archive of the database is missing: {archive.Safe()}");
        }

        using var zip = ZipFile.OpenRead(archive);
        var held = zip.Entries.Select(entry => entry.FullName).ToHashSet(StringComparer.Ordinal);
        var missing = files.Where(file => !held.Contains(EntryName(file))).Order(StringComparer.Ordinal).ToList();
        if (missing.Count > 0)
        {
            throw new ToolFailure(
                $"{missing.Count} of {files.Length} .cs files are not in the database source archive, "
                + $"first {missing[0].Safe()}");
        }
    }

    private static string EntryName(string file) => Path.GetFullPath(file).Replace('\\', '/').TrimStart('/');
}
