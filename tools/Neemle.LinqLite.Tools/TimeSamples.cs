using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// Nanoseconds per call of one scenario per round: off, on, and a second off process as the control.
internal sealed record TimeSamples(string Name, List<double> Off, List<double> On, List<double> Control)
{
    public static TimeSamples Empty(string name)
    {
        return new TimeSamples(name, [], [], []);
    }

    public List<double> Side(int side)
    {
        return side switch
        {
            0 => Off,
            1 => On,
            _ => Control,
        };
    }
}
