using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// A refusal names a reason of the fixed list; "measured not better" also names the run that measured it.
internal static class LedgerReasons
{
    public const string Measured = "measured-not-better";

    public static IEnumerable<string> Problems(Ledger ledger, string owner, string? reason, string? run)
    {
        if (reason is null || !ledger.Reasons.ContainsKey(reason))
        {
            yield return $"{owner}: '{reason}' is no reason of the fixed list";
        }

        if (reason == Measured && string.IsNullOrWhiteSpace(run))
        {
            yield return $"{owner}: {Measured} names no run";
        }
    }
}
