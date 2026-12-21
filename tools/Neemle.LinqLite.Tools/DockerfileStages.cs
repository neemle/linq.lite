using System;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class DockerfileStages
{
    public static string[] ReadLines(string root)
    {
        return File.ReadAllLines(PathIn(root));
    }

    public static SdkStage[] Stages(string[] lines)
    {
        var stages = lines.Select(SdkStage.Parse).OfType<SdkStage>().ToArray();
        return stages.Length > 0
            ? stages
            : throw new FormatException("the Dockerfile has no FROM line of the form sdk-<channel>");
    }

    public static string[] Replace(string[] lines, Func<SdkStage, SdkStage> next)
    {
        return lines.Select(line => Rewrite(line, next)).ToArray();
    }

    public static void WriteLines(string root, string[] lines)
    {
        File.WriteAllText(PathIn(root), string.Join('\n', lines) + "\n");
    }

    private static string PathIn(string root)
    {
        return Path.Combine(root, "docker", "demo-aot.Dockerfile");
    }

    private static string Rewrite(string line, Func<SdkStage, SdkStage> next)
    {
        var stage = SdkStage.Parse(line);
        if (stage is null)
        {
            return line;
        }

        var updated = next(stage);
        return updated == stage ? line : updated.Render();
    }
}
