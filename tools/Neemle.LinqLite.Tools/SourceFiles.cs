using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class SourceFiles
{
    public static IReadOnlyList<string> CSharp(string root)
    {
        return List(root, "src", "tests", "samples", "tools")
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal))
            .ToList();
    }

    public static void RequireSome(IEnumerable<string> listed, string root)
    {
        if (!listed.Any())
        {
            throw new ToolFailure($"nothing to read under {root}: give the root of the repository");
        }
    }

    public static IReadOnlyList<string> List(string root, params string[] pathspecs)
    {
        string[] options = ["-C", root, "ls-files", "-z", "-co", "--exclude-standard", "--"];
        var result = ProcessRunner.Capture("git", options.Concat(pathspecs));
        if (result.ExitCode != 0)
        {
            throw new ToolFailure($"git ls-files failed in {root}: {result.Errors.Trim()}");
        }

        return result.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(path => File.Exists(Path.Combine(root, path)))
            .Order(StringComparer.Ordinal)
            .ToList();
    }
}
