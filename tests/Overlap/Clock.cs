using System.Diagnostics;
using System.Globalization;

// The wall time of the fastest round, in nanoseconds for one chain of one thread.
internal static class Clock
{
    private const int Chains = 200_000;

    private const int Rounds = 5;

    public static double Best(Func<int> chain, int expected, int threads)
    {
        var best = double.MaxValue;
        for (var round = 0; round < Rounds; round++)
        {
            best = Math.Min(best, Round(chain, expected, threads));
        }

        return best;
    }

    private static double Round(Func<int> chain, int expected, int threads)
    {
        using var gate = new Barrier(threads + 1);
        var wrong = 0;
        var workers = new Thread[threads];
        for (var thread = 0; thread < threads; thread++)
        {
            workers[thread] = new Thread(() =>
            {
                gate.SignalAndWait();
                for (var i = 0; i < Chains; i++)
                {
                    if (chain() != expected)
                    {
                        Interlocked.Increment(ref wrong);
                    }
                }

                gate.SignalAndWait();
            });
            workers[thread].Start();
        }

        gate.SignalAndWait();
        var watch = Stopwatch.StartNew();
        gate.SignalAndWait();
        watch.Stop();
        foreach (var worker in workers)
        {
            worker.Join();
        }

        return wrong == 0
            ? watch.Elapsed.TotalNanoseconds / Chains
            : throw new InvalidOperationException("wrong results: " + wrong.ToString(CultureInfo.InvariantCulture));
    }
}
