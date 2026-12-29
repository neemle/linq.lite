using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// The owner's bar: strictly fewer bytes, or none where System.Linq takes none, and strictly fewer instructions.
internal static class StrictRule
{
    public static IReadOnlyList<string> Failures(StrictRow row, StrictMargin margin)
    {
        List<string> failures = [];
        if (!row.SameResult)
        {
            failures.Add("result");
        }

        if (!BytesPass(row))
        {
            failures.Add("bytes");
        }

        if (!InstructionsPass(row, margin))
        {
            failures.Add("instructions");
        }

        return failures;
    }

    private static bool BytesPass(StrictRow row)
    {
        return row.OnBytes < row.OffBytes || (row.OnBytes == 0 && row.OffBytes == 0);
    }

    private static bool InstructionsPass(StrictRow row, StrictMargin margin)
    {
        var noise = Math.Max((decimal)margin.Instructions * row.Calls, (decimal)margin.Relative * row.OffIr);
        return row.OffIr - row.OnIr > noise;
    }
}
