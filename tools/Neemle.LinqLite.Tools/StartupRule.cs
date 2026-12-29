using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// NativeAOT allocates reference statics at start-up: no site may add such a block, but for its cached carrier's one.
internal static class StartupRule
{
    private static readonly (string Unit, Func<StartupCost, long> Value)[] Figures =
        [("bytes", cost => cost.Bytes), ("instructions", cost => cost.Instructions)];

    private static readonly (StartupArm On, StartupArm Off, string Site, bool KeepsABlock)[] Pairs =
    [
        (StartupArm.On, StartupArm.Off, "a call site", false),
        (StartupArm.ShapesOn, StartupArm.ShapesOff, "a call site of a shape of its own", true),
        (StartupArm.GenericOn, StartupArm.GenericOff, "a generic call site", true),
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

            foreach (var (on, off, site, keeps) in Pairs)
            {
                var extra = table.Over(on, off, value);
                if (keeps ? extra > block : extra >= block)
                {
                    var bound = keeps ? "above" : "not below";
                    yield return $"FAIL {site} adds {FixedFormat.Format(extra, 1)} {unit} at start-up over "
                        + $"System.Linq, {bound} the {FixedFormat.Format(block, 1)} {unit} of a class with one "
                        + "reference static";
                }
            }
        }
    }
}
