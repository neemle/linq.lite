using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// Nanoseconds per call of one scenario per round: off, on, off again as the control; Ordinal fixes the side order.
internal sealed record TimeSamples(string Name, int Ordinal, List<double> Off, List<double> On, List<double> Control)
{
    public static TimeSamples Empty(string name, int ordinal)
    {
        return new TimeSamples(name, ordinal, [], [], []);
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
