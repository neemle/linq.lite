using System;
using System.Collections.Generic;
using System.Threading;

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

    public IReadOnlyList<TResult> Outcome()
    {
        var first = Array.FindIndex(failures, f => f is not null);
        return first < 0 ? results : throw failures[first]!;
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
        }
    }
}
