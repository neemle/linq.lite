using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// When both runs are cut, neither holds every test, so the count of those not run is only a lower bound.
internal sealed record UpstreamTally(
    int Passed,
    int Failed,
    IReadOnlyDictionary<string, int> NotRun,
    bool NotRunIsLowerBound = false)
{
    private const string NoReason = "no reason given";

    public static UpstreamTally Of(UpstreamRun run, UpstreamRun other)
    {
        var passed = run.Cases.Count(c => c.Outcome == TrxCase.Passed);
        var reasons = run.Cases
            .Where(c => c.Outcome is not (TrxCase.Passed or TrxCase.Failed))
            .GroupBy(c => c.Message.Length == 0 ? NoReason : c.Message)
            .ToDictionary(group => group.Key, group => group.Count());
        if (run.Cut is { } cut)
        {
            reasons[cut] = UpstreamNames.Minus(Names(other), Names(run)).Count + reasons.GetValueOrDefault(cut);
        }

        return new UpstreamTally(passed, run.Failed.Count, reasons, run.Cut is not null && other.Cut is not null);
    }

    private static IEnumerable<string> Names(UpstreamRun run)
    {
        return run.Cases.Select(c => c.Name);
    }
}
