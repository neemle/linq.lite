using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Neemle.LinqLite.Tools;

internal static class ParallelOrdered
{
    public static IReadOnlyList<TResult> Map<TItem, TResult>(
        IReadOnlyList<TItem> items,
        int degree,
        Func<TItem, int, TResult> work)
    {
        if (degree < 1)
        {
            throw new ToolFailure($"at least one worker is needed, got {degree}");
        }

        var results = new TResult[items.Count];
        var failures = new Exception?[items.Count];
        var next = -1;
        var stopped = 0;

        void Drain()
        {
            while (Volatile.Read(ref stopped) == 0)
            {
                var index = Interlocked.Increment(ref next);
                if (index >= items.Count)
                {
                    return;
                }

                try
                {
                    results[index] = work(items[index], index);
                }
                catch (Exception error)
                {
                    failures[index] = error;
                    Volatile.Write(ref stopped, 1);
                }
            }
        }

        var workers = Enumerable.Range(0, Math.Min(degree, items.Count)).Select(_ => new Thread(Drain)).ToList();
        workers.ForEach(w => w.Start());
        workers.ForEach(w => w.Join());
        var first = Array.FindIndex(failures, f => f is not null);
        return first < 0 ? results : throw failures[first]!;
    }
}
