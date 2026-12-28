using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// NativeAOT allocates the reference statics of every compiled type at start-up; no site may bring such a block along.
internal static class StartupRule
{
    private static readonly (string Unit, Func<StartupCost, long> Value)[] Figures =
        [("bytes", cost => cost.Bytes), ("instructions", cost => cost.Instructions)];

    private static readonly (StartupArm On, StartupArm Off, string Site)[] Pairs =
    [
        (StartupArm.On, StartupArm.Off, "a call site"),
        (StartupArm.ShapesOn, StartupArm.ShapesOff, "a call site of a shape of its own"),
        (StartupArm.GenericOn, StartupArm.GenericOff, "a generic call site"),
    ];

    public static IEnumerable<string> Failures(StartupTable table)
    {
        foreach (var (unit, value) in Figures)
        {
            var block = table.PerSite(StartupArm.Single, value);
            if (block <= 0)
            {
                yield return $"FAIL positive control: a class with one reference static adds no {unit} at start-up";
                continue;
            }

            foreach (var (on, off, site) in Pairs)
            {
                var extra = table.Over(on, off, value);
                if (extra >= block)
                {
                    yield return $"FAIL {site} adds {FixedFormat.Format(extra, 1)} {unit} at start-up over "
                        + $"System.Linq, not below the {FixedFormat.Format(block, 1)} {unit} of a class with one "
                        + "reference static";
                }
            }
        }
    }
}
