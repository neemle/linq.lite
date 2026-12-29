using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal sealed class UpstreamFetch(string branch, string work, Func<UpstreamStep, ProcessResult> run)
{
    public const string FolderVariable = "UPSTREAM_DIR";

    private const string NotFetched = "not fetched (" + FolderVariable + ")";

    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(10);

    private static readonly Dictionary<string, string> Variables = new() { ["GIT_TERMINAL_PROMPT"] = "0" };

    private static readonly string[] RuntimePaths =
    [
        "src/libraries/System.Linq/tests",
        "src/libraries/Common/tests",
        "src/libraries/Common/src",
    ];

    private static readonly string[] ArcadePaths =
    [
        "src/Microsoft.DotNet.XUnitExtensions.Shared",
        "src/Microsoft.DotNet.XUnitV3Extensions",
    ];

    public UpstreamTree Tree(string? folder)
    {
        return string.IsNullOrEmpty(folder) ? Fetched() : Given(Path.GetFullPath(folder));
    }

    private static UpstreamTree Given(string folder)
    {
        var runtime = Path.Join(folder, "runtime");
        var arcade = Path.Join(folder, "arcade");
        var missing = new[] { runtime, arcade }.FirstOrDefault(path => !Directory.Exists(path));
        return missing is null
            ? new UpstreamTree(runtime, arcade, NotFetched, NotFetched)
            : throw new ToolFailure($"{FolderVariable} holds no {Path.GetFileName(missing)} folder");
    }

    private UpstreamTree Fetched()
    {
        var runtime = Clone("runtime", RuntimePaths);
        var arcade = Clone("arcade", ArcadePaths);
        return new UpstreamTree(Path.Join(work, "runtime"), Path.Join(work, "arcade"), runtime, arcade);
    }

    private string Clone(string name, string[] paths)
    {
        var url = $"https://github.com/dotnet/{name}";
        Git(["clone", "--depth", "1", "--filter=blob:none", "--sparse", "--branch", branch, url, name], name);
        Git(["-C", name, "sparse-checkout", "set", .. paths]);
        return Git(["-C", name, "rev-parse", "HEAD"]).Output.Trim();
    }

    private ProcessResult Git(string[] arguments, string? made = null)
    {
        var step = new UpstreamStep("git", arguments, work, Variables, Limit);
        var first = run(step);
        if (first.ExitCode != 0 && made is not null)
        {
            Remove(Path.Join(work, made));
        }

        var last = first.ExitCode == 0 ? first : run(step);
        return last.ExitCode == 0
            ? last
            : throw new ToolFailure($"git {string.Join(' ', arguments)} failed twice: {last.Errors.Trim().Safe()}");
    }

    // A clone stopped part way leaves its folder, and git refuses to clone into it.
    private static void Remove(string folder)
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
