using System;
using System.Collections.Generic;
using System.Linq;

namespace Neemle.LinqLite.Tools;

internal static class UpstreamNames
{
    // The names of left, each as often as it is there more often than in right, in ordinal order.
    public static IReadOnlyList<string> Minus(IEnumerable<string> left, IEnumerable<string> right)
    {
        var taken = right.CountBy(name => name).ToDictionary();
        return
        [
            .. left.CountBy(name => name)
                .Select(pair => (Name: pair.Key, Count: pair.Value - taken.GetValueOrDefault(pair.Key)))
                .SelectMany(rest => Enumerable.Repeat(rest.Name, Math.Max(0, rest.Count)))
                .Order(StringComparer.Ordinal),
        ];
    }
}
