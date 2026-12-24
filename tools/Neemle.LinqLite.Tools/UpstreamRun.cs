using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// Cut is why the run ended before its last test, or null.
internal sealed record UpstreamRun(IReadOnlyList<TrxCase> Cases, string? Cut)
{
    public const string HostEnded = "host ended";

    public const string TimeLimit = "time limit";

    private static readonly string[] Aborts = ["test run aborted", "active test run was aborted"];

    public IReadOnlyList<string> Failed { get; } =
        [.. Cases.Where(c => c.Outcome == TrxCase.Failed).Select(c => c.Name)];

    public static string? CutOf(ProcessResult result)
    {
        var text = $"{result.Output}\n{result.Errors}";
        if (result.ExitCode == ProcessRunner.LimitExitCode || Says(text, "test run timeout of"))
        {
            return TimeLimit;
        }

        return Aborts.Any(abort => Says(text, abort)) ? HostEnded : null;
    }

    private static bool Says(string text, string phrase)
    {
        return text.Contains(phrase, StringComparison.OrdinalIgnoreCase);
    }
}
