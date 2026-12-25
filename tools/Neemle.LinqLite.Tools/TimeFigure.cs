using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

// One side of a scenario against its off side: the medians over the rounds and the verdict of the rule.
internal sealed record TimeFigure(double Nanoseconds, double Ratio, double Difference, int Above, TimeOutcome Outcome)
{
    public static TimeFigure Of(IReadOnlyList<double> off, IReadOnlyList<double> other)
    {
        return new TimeFigure(
            Median(other),
            Median(off.Zip(other, (a, b) => b / a)),
            Median(off.Zip(other, (a, b) => b - a)),
            TimeVerdict.Above(off, other),
            TimeVerdict.Judge(off, other));
    }

    public static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
