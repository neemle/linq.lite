using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// NativeAOT allocates the reference statics of every compiled type at start-up; no site may bring such a block along.
internal static class StartupRule
{
    private static readonly (string Unit, Func<StartupCost, long> Value)[] Figures =
        [("bytes", cost => cost.Bytes), ("instructions", cost => cost.Instructions)];

    public static IEnumerable<string> Failures(StartupTable table)
    {
        foreach (var (unit, value) in Figures)
        {
            var block = table.PerSite(StartupArm.Single, value);
            var extra = table.Extra(value);
            if (block <= 0)
            {
                yield return $"FAIL positive control: a class with one reference static adds no {unit} at start-up";
            }
            else if (extra >= block)
            {
                yield return $"FAIL a call site adds {FixedFormat.Format(extra, 1)} {unit} at start-up over "
                    + $"System.Linq, not below the {FixedFormat.Format(block, 1)} {unit} of a class with one "
                    + "reference static";
            }
        }
    }
}
