using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace LinqLite.Generator;

// Maps items on the thread pool: the results keep the places of their items, and an exception keeps its own type.
internal static class SideBySide
{
    public static List<TResult> Map<TItem, TResult>(
        IEnumerable<TItem> items,
        Func<TItem, TResult> map,
        CancellationToken cancellationToken)
    {
        var started = items.Select(item => Task.Run(() => map(item), cancellationToken)).ToList();
        return started.Select(task => task.GetAwaiter().GetResult()).ToList();
    }
}
