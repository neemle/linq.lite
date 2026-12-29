using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

// A refusal names a reason of the fixed list; "measured not better" also names the run that measured it.
internal static class LedgerReasons
{
    public const string Measured = "measured-not-better";

    private static readonly Regex CiRun = new(
        @"^(https://github\.com/[^/\s]+/[^/\s]+/actions/runs/)?[0-9]+\z", RegexOptions.CultureInvariant);

    public static IEnumerable<string> Problems(Ledger ledger, string owner, string? reason, string? run)
    {
        if (reason is null || !ledger.Reasons.ContainsKey(reason))
        {
            yield return $"{owner}: '{reason}' is no reason of the fixed list";
        }

        if (reason != Measured)
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(run))
        {
            yield return $"{owner}: {Measured} names no run";
        }
        else if (!CiRun.IsMatch(run))
        {
            yield return $"{owner}: {Measured} names '{run}', no CI run by its number or address";
        }
    }
}
