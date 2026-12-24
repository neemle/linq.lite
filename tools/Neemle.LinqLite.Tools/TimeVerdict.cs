using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal enum TimeOutcome
{
    Slower,
    NotSeparated,
    Same,
    Faster,
}

// The decision rule. A round is above the margin when the other side takes more than the off side of the same round
// by over a tenth of it and over one nanosecond, below it in the mirror case. Twelve rounds screen every scenario;
// a scenario above in ten of them is measured up to twenty six times and is slower when at most two rounds are not.
internal static class TimeVerdict
{
    public const int ScreenRounds = 12;

    public const int ConfirmRounds = 26;

    private const int Misses = 2;

    private const double Margin = 0.10;

    private const double FloorNanoseconds = 1;

    public static int Position(double off, double other)
    {
        var allowed = Math.Max(Margin * off, FloorNanoseconds);
        var difference = other - off;
        return difference > allowed ? 1 : difference < -allowed ? -1 : 0;
    }

    public static int Above(IReadOnlyList<double> off, IReadOnlyList<double> other)
    {
        return Positions(off, other).Count(p => p > 0);
    }

    public static TimeOutcome Judge(IReadOnlyList<double> off, IReadOnlyList<double> other)
    {
        var all = Positions(off, other);
        if (all.Count < ScreenRounds)
        {
            return TimeOutcome.NotSeparated;
        }

        var screen = all.Take(ScreenRounds).ToList();
        var above = screen.Count(p => p > 0);
        var below = screen.Count(p => p < 0);
        if (above <= Misses && below <= Misses)
        {
            return TimeOutcome.Same;
        }

        if (below >= ScreenRounds - Misses)
        {
            return TimeOutcome.Faster;
        }

        var confirmed = all.Count >= ConfirmRounds && all.Count(p => p <= 0) <= Misses;
        return confirmed ? TimeOutcome.Slower : TimeOutcome.NotSeparated;
    }

    // Whether further rounds can still confirm the scenario as slower.
    public static bool Open(IReadOnlyList<double> off, IReadOnlyList<double> other)
    {
        var all = Positions(off, other);
        return all.Count < ConfirmRounds
            && Candidate(off, other)
            && all.Count(p => p <= 0) <= Misses;
    }

    public static bool Candidate(IReadOnlyList<double> off, IReadOnlyList<double> other)
    {
        return Positions(off, other).Take(ScreenRounds).Count(p => p > 0) >= ScreenRounds - Misses;
    }

    private static List<int> Positions(IReadOnlyList<double> off, IReadOnlyList<double> other)
    {
        return off.Zip(other, Position).ToList();
    }
}
