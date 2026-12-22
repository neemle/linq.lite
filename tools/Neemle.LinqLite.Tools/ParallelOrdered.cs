using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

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
        var workers = Enumerable.Range(0, Math.Min(degree, items.Count)).Select(_ => Start(drain.Run)).ToList();
        return drain.Outcome(workers);
    }

    private static Task Start(Action run)
    {
        var dedicated = TaskCreationOptions.LongRunning;
        return Task.Factory.StartNew(run, CancellationToken.None, dedicated, TaskScheduler.Default);
    }
}
