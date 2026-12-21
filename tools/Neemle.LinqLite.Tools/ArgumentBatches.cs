using System.Collections.Generic;

namespace Neemle.LinqLite.Tools;

internal static class ArgumentBatches
{
    private const int PerValue = 5;

    public static IReadOnlyList<IReadOnlyList<string>> Split(IReadOnlyList<string> values, int budget)
    {
        var batches = new List<IReadOnlyList<string>>();
        var current = new List<string>();
        var used = 0;
        foreach (var value in values)
        {
            var cost = value.Length + PerValue;
            if (current.Count > 0 && used + cost > budget)
            {
                batches.Add(current);
                current = [];
                used = 0;
            }

            current.Add(value);
            used += cost;
        }

        if (current.Count > 0)
        {
            batches.Add(current);
        }

        return batches;
    }
}
