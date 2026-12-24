using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class TimeRounds
{
    // Every order of the three sides, reshuffled each round in new processes, the same in every run.
    private static readonly int[][] Orders =
        [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];

    public static IReadOnlyList<TimeSamples> Run(IReadOnlyList<string> names, InstrBinary off, InstrBinary on)
    {
        var samples = names.Select(TimeSamples.Empty).ToList();
        for (var round = 0; round < TimeVerdict.ConfirmRounds; round++)
        {
            var wanted = round < TimeVerdict.ScreenRounds ? samples : samples.Where(Open).ToList();
            if (wanted.Count == 0)
            {
                break;
            }

            Round(Shuffle(wanted, round), off, on, round);
        }

        return samples;
    }

    public static int[] Order(int scenario, int round)
    {
        return Orders[(scenario + round) % Orders.Length];
    }

    public static IReadOnlyList<TimeSamples> Shuffle(IReadOnlyList<TimeSamples> samples, int round)
    {
        var shuffled = samples.ToArray();
        new Random(round).Shuffle(shuffled);
        return shuffled;
    }

    private static bool Open(TimeSamples samples)
    {
        return TimeVerdict.Open(samples.Off, samples.On) || TimeVerdict.Open(samples.Off, samples.Control);
    }

    private static void Round(IReadOnlyList<TimeSamples> samples, InstrBinary off, InstrBinary on, int round)
    {
        using var first = TimeWorker.Start(off);
        using var second = TimeWorker.Start(on);
        using var control = TimeWorker.Start(off);
        TimeWorker[] workers = [first, second, control];
        for (var i = 0; i < samples.Count; i++)
        {
            foreach (var side in Order(i, round))
            {
                samples[i].Side(side).Add(workers[side].Sample(samples[i].Name));
            }
        }
    }
}
