using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

// The nanoseconds per call of one scenario, one figure per round: generator off, generator on, and a second off
// process that is the control, so a worker that cannot tell a binary from itself is seen.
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
