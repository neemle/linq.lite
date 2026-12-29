using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class UpstreamWorkDir
{
    public static string? Problem(string work, string root)
    {
        if (!Path.IsPathFullyQualified(work))
        {
            return "the work directory must be an absolute path";
        }

        if (Inside(Resolved(work), Resolved(root)))
        {
            return "the work directory is inside the repository";
        }

        var taken = File.Exists(work) || (Directory.Exists(work) && Directory.EnumerateFileSystemEntries(work).Any());
        return taken ? "the work directory exists and is not an empty directory" : null;
    }

    private static bool Inside(string path, string root)
    {
        var relative = Path.GetRelativePath(root, path);
        var above = relative.Split(Path.DirectorySeparatorChar)[0] == "..";
        return !above && !Path.IsPathRooted(relative);
    }

    private static string Resolved(string path)
    {
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (Path.GetDirectoryName(full) is not { } parent)
        {
            return full;
        }

        var joined = Path.Join(Resolved(parent), Path.GetFileName(full));
        var target = Directory.Exists(joined) ? Directory.ResolveLinkTarget(joined, true) : null;
        return target is null ? joined : Resolved(target.FullName);
    }
}
