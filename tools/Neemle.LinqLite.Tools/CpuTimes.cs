using System;
using System.Globalization;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// The first line of /proc/stat: ticks since boot summed over all processors.
internal readonly record struct CpuTimes(long Idle, long Total)
{
    private const int IdleField = 3;

    private const int WaitField = 4;

    // user, nice, system, idle, iowait, irq, softirq, steal; the guest fields after them are part of user and nice.
    private const int Fields = 8;

    public static CpuTimes? Parse(string text)
    {
        var words = text.Split('\n')[0].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length <= Fields || words[0] != "cpu")
        {
            return null;
        }

        var ticks = words.Skip(1).Take(Fields).Select(w => long.Parse(w, CultureInfo.InvariantCulture)).ToList();
        return new CpuTimes(ticks[IdleField] + ticks[WaitField], ticks.Sum());
    }

    public double? BusyPercentSince(CpuTimes earlier)
    {
        var total = Total - earlier.Total;
        return total <= 0 ? null : 100.0 * (total - (Idle - earlier.Idle)) / total;
    }
}
