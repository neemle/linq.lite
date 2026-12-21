using System.IO;

namespace Neemle.LinqLite.Tools;

internal static class RepoRoot
{
    public static string Find()
    {
        var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LinqLite.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new ToolFailure("LinqLite.slnx not found above the current directory");
    }
}
