using System;
using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal sealed class StartupTable(IReadOnlyDictionary<(string Arm, int Sites), StartupCost> costs)
{
    private const int Few = 10;

    private const int Many = 100;

    public StartupCost At(StartupArm arm, int sites)
    {
        return costs[(arm.Name, sites)];
    }

    // The cost of one more site, read between two programs of one arm, so that what every process pays drops out.
    public double PerSite(StartupArm arm, Func<StartupCost, long> value)
    {
        return Grown(arm, value) / (double)(Many - Few);
    }

    public double Extra(Func<StartupCost, long> value)
    {
        return Over(StartupArm.On, StartupArm.Off, value);
    }

    public double Over(StartupArm on, StartupArm off, Func<StartupCost, long> value)
    {
        return (Grown(on, value) - Grown(off, value)) / (double)(Many - Few);
    }

    private long Grown(StartupArm arm, Func<StartupCost, long> value)
    {
        return value(At(arm, Many)) - value(At(arm, Few));
    }
}
