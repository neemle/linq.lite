using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// NativeAOT allocates the reference statics of every compiled type at start-up; no site may bring such a block along.
internal static class StartupRule
{
    public static IEnumerable<string> Failures(StartupTable table)
    {
        var block = table.PerSite(StartupArm.Statics, cost => cost.Bytes);
        if (block <= 0)
        {
            yield return "FAIL positive control: the program of statics allocates nothing for a site at start-up";
            yield break;
        }

        var extra = table.Extra(cost => cost.Bytes);
        if (extra >= block)
        {
            yield return $"FAIL a call site adds {FixedFormat.Format(extra, 1)} bytes at start-up over System.Linq, "
                + $"not below the {FixedFormat.Format(block, 1)} bytes of one block of slot statics";
        }
    }
}
