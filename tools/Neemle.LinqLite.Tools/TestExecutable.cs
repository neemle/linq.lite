using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class TestExecutable
{
    public static string Find(string projectDirectory)
    {
        var name = new DirectoryInfo(Path.GetFullPath(projectDirectory)).Name;
        var found = Candidates(projectDirectory, name).ToList();
        var where = $"{projectDirectory}/bin";
        return found.Count == 1
            ? found[0]
            : throw new ToolFailure($"expected one built {name} executable under {where}, found {found.Count}");
    }

    private static IEnumerable<string> Candidates(string projectDirectory, string name)
    {
        var bin = Path.Combine(projectDirectory, "bin");
        if (!Directory.Exists(bin))
        {
            return [];
        }

        return Directory.EnumerateDirectories(bin)
            .SelectMany(Directory.EnumerateDirectories)
            .SelectMany(directory => new[] { Path.Combine(directory, name), Path.Combine(directory, name + ".exe") })
            .Where(File.Exists);
    }
}
