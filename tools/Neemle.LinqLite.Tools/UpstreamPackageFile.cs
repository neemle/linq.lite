using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Neemle.LinqLite.Tools;

internal static class UpstreamPackageFile
{
    private const string Head = "Neemle.LinqLite.";

    private const string Tail = ".nupkg";

    public static string Expected(string root)
    {
        var project = XDocument.Load(Path.Join(root, "src", "Package", "Package.csproj"));
        var prefix = project.Descendants("VersionPrefix").FirstOrDefault()?.Value;
        var suffix = project.Descendants("VersionSuffix").FirstOrDefault()?.Value;
        return Head + prefix + (string.IsNullOrEmpty(suffix) ? "" : "-" + suffix) + Tail;
    }

    public static string? Version(string root)
    {
        var folder = Path.Join(root, "artifacts");
        var files = Directory.Exists(folder) ? Directory.GetFiles(folder, "*" + Tail) : [];
        return files is [var file] && Path.GetFileName(file) == Expected(root)
            ? Path.GetFileName(file)[Head.Length..^Tail.Length]
            : null;
    }
}
