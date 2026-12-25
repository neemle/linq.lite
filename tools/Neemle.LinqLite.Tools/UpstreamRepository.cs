using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed class UpstreamRepository(string root, Func<UpstreamStep, ProcessResult> run)
{
    private static readonly Dictionary<string, string> NoVariables = [];

    public string Head()
    {
        return Git("rev-parse", "HEAD").Trim();
    }

    public string Status()
    {
        return Git("status", "--porcelain");
    }

    private string Git(params string[] arguments)
    {
        var result = run(new UpstreamStep("git", arguments, root, NoVariables, TimeSpan.FromMinutes(5)));
        return result.ExitCode == 0
            ? result.Output
            : throw new ToolFailure($"git {arguments[0]} failed in the repository: {result.Errors.Trim().Safe()}");
    }
}
