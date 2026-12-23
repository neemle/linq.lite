using System.IO;

namespace Neemle.LinqLite.Tools;

internal static class TestProject
{
    public static string NameOf(string directory)
    {
        return new DirectoryInfo(Path.GetFullPath(directory)).Name;
    }
}
