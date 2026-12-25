using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Xml.Linq;

namespace Neemle.LinqLite.Tools;

// The package and every dll in it, read from the nupkg alone: an own assembly takes the version and licence of the
// nuspec, a bundled one the version and licence the third-party notice of the package states.
internal static class PackageContents
{
    private const string Notice = "THIRD-PARTY-NOTICES.txt";

    private const string ProjectPrefix = "Project: ";

    private const string LicencePrefix = "Licence: ";

    public static (PackageComponent Package, IReadOnlyList<PackageComponent> Assemblies) Read(string nupkg)
    {
        using var archive = ZipFile.OpenRead(nupkg);
        var package = Package(archive);
        var notice = Lines(archive, Notice);
        var assemblies = archive.Entries
            .Where(entry => entry.FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .OrderBy(entry => entry.FullName, StringComparer.Ordinal)
            .Select(entry => Assembly(entry, package, notice))
            .ToList();
        return (package, assemblies);
    }

    private static PackageComponent Package(ZipArchive archive)
    {
        var nuspec = archive.Entries.SingleOrDefault(entry =>
            entry.FullName == entry.Name && entry.Name.EndsWith(".nuspec", StringComparison.Ordinal))
            ?? throw new ToolFailure("the package has no nuspec");
        using var stream = nuspec.Open();
        var metadata = XDocument.Load(stream).Root!.Elements()
            .Single(element => element.Name.LocalName == "metadata")
            .Elements()
            .ToList();
        var licence = metadata.SingleOrDefault(element =>
            element.Name.LocalName == "license" && (string?)element.Attribute("type") == "expression")
            ?? throw new ToolFailure("the nuspec declares no licence expression");
        if (!Names(licence.Value))
        {
            throw new ToolFailure("the licence expression of the nuspec is blank");
        }

        return new PackageComponent(Value(metadata, "id"), Value(metadata, "version"), licence.Value, null);
    }

    private static string Value(IEnumerable<XElement> metadata, string name) =>
        metadata.Single(element => element.Name.LocalName == name).Value;

    private static List<string> Lines(ZipArchive archive, string name)
    {
        var entry = archive.GetEntry(name);
        if (entry is null)
        {
            return [];
        }

        using var reader = new StreamReader(entry.Open());
        var lines = new List<string>();
        while (reader.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        return lines;
    }

    private static PackageComponent Assembly(ZipArchiveEntry entry, PackageComponent package, List<string> notice)
    {
        var name = Path.GetFileNameWithoutExtension(entry.Name);
        using var stream = entry.Open();
        var hash = Convert.ToHexStringLower(SHA256.HashData(stream));
        if (name.StartsWith(package.Name + ".", StringComparison.Ordinal))
        {
            return package with { Name = name, Sha256 = hash };
        }

        var at = notice.FindIndex(line => line.StartsWith(name + " ", StringComparison.Ordinal));
        var licence = at < 0 ? null : LicenceOfEntry(notice, at);
        return licence is null
            ? throw new ToolFailure($"no licence source for {entry.FullName.Safe()}: {Notice} states none for it")
            : new PackageComponent(name, notice[at][(name.Length + 1)..], licence, hash);
    }

    // An entry is its name line, its project line and its licence line: any other line there ends the search, so
    // the licence of the next entry is never taken.
    private static string? LicenceOfEntry(List<string> notice, int at)
    {
        var line = notice.Skip(at + 1)
            .SkipWhile(text => text.StartsWith(ProjectPrefix, StringComparison.Ordinal))
            .FirstOrDefault();
        var value = line?.StartsWith(LicencePrefix, StringComparison.Ordinal) == true
            ? line[LicencePrefix.Length..]
            : null;
        return Names(value) ? value : null;
    }

    private static bool Names(string? licence) => licence is not null && licence.Any(char.IsAsciiLetterOrDigit);
}
