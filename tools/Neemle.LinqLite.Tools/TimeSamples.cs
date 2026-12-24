using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// The nanoseconds per call of one scenario, one figure per round: generator off, generator on, and a second off
// process that is the control, so a worker that cannot tell a binary from itself is seen. The ordinal is the
// scenario's place in the full list of names.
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
