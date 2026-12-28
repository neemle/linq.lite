using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed partial record UpstreamBuildResult(bool Built, IReadOnlyList<string> Errors)
{
    private const int MaxErrors = 20;

    private const string Stopped = "the build was stopped at its time limit";

    public static UpstreamBuildResult From(ProcessResult result)
    {
        if (result.ExitCode == 0)
        {
            return new UpstreamBuildResult(true, []);
        }

        var lines = $"{result.Output}\n{result.Errors}".Split('\n')
            .Select(UpstreamText.OneLine)
            .Where(line => line.Length > 0)
            .ToList();
        var errors = lines.Where(line => Error().IsMatch(line)).Distinct().Take(MaxErrors).ToList();
        string[] limit = result.ExitCode == ProcessRunner.LimitExitCode ? [Stopped] : [];
        return new UpstreamBuildResult(false, [.. limit, .. errors.Count > 0 ? errors : lines.TakeLast(MaxErrors)]);
    }

    [GeneratedRegex(@"\berror [A-Z]+[0-9]+\b|(?:^|: )error ?:")]
    private static partial Regex Error();
}
