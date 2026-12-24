using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace Neemle.LinqLite.Tools;

internal sealed class OrderedDrain<TItem, TResult>(IReadOnlyList<TItem> items, Func<TItem, int, TResult> work)
{
    private readonly TResult[] results = new TResult[items.Count];
    private readonly Exception?[] failures = new Exception?[items.Count];
    private int next = -1;
    private int stopped;

    public void Run()
    {
        while (Volatile.Read(ref stopped) == 0)
        {
            var index = Interlocked.Increment(ref next);
            if (index >= items.Count)
            {
                return;
            }

            Try(index);
        }
    }

    public IReadOnlyList<TResult> Outcome(IReadOnlyList<Task> workers)
    {
        Task.WaitAll(workers.Select(w => w.ContinueWith(t => t.Exception is null, TaskScheduler.Default)).ToArray());
        var first = Array.FindIndex(failures, f => f is not null);
        if (first >= 0)
        {
            ExceptionDispatchInfo.Throw(failures[first]!);
        }

        Task.WaitAll(workers);
        return results;
    }

    private void Try(int index)
    {
        try
        {
            results[index] = work(items[index], index);
        }
        catch (Exception error)
        {
            failures[index] = error;
            Volatile.Write(ref stopped, 1);
            throw;
        }
    }
}
