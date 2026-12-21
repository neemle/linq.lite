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

        var drain = new OrderedDrain<TItem, TResult>(items, work);
        var workers = Enumerable.Range(0, Math.Min(degree, items.Count)).Select(_ => new Thread(drain.Run)).ToList();
        workers.ForEach(w => w.Start());
        workers.ForEach(w => w.Join());
        return drain.Outcome();
    }
}
