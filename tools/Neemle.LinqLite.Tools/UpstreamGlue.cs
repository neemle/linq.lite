using System.IO;

namespace Neemle.LinqLite.Tools;

internal static class UpstreamGlue
{
    public const string Folder = "glue";

    private const string Empty = "<Project />\n";

    private static readonly string[] Cuts =
    [
        "Directory.Build.props",
        "Directory.Build.targets",
        "Directory.Packages.props",
    ];

    public static void Write(
        string root,
        string work,
        string arcade,
        UpstreamPackages packages,
        UpstreamCompile compile)
    {
        var glue = Path.Join(work, Folder);
        Directory.CreateDirectory(glue);
        foreach (var name in Cuts)
        {
            File.WriteAllText(Path.Join(glue, name), Empty);
        }

        File.Copy(Path.Join(root, "global.json"), Path.Join(glue, "global.json"));
        File.WriteAllText(Path.Join(glue, "nuget.config"), UpstreamProjects.Feeds(Path.Join(root, "artifacts")));
        File.WriteAllText(Path.Join(glue, UpstreamProjects.ConfigFile), UpstreamProjects.Config);
        File.WriteAllText(Path.Join(glue, UpstreamProjects.ExtensionsFile), UpstreamProjects.Extensions(arcade));
        File.WriteAllText(
            Path.Join(glue, UpstreamProjects.TestsFile),
            UpstreamProjects.Tests(packages, compile.Included));
    }
}
