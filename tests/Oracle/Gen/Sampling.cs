namespace LinqLite.Oracle;

public static class Sampling
{
    public const int Seed = 216;

    public static IReadOnlyList<T> Pick<T>(IReadOnlyList<T> all, int cap, int seed)
    {
        if (all.Count <= cap)
        {
            return all;
        }

        var indices = Enumerable.Range(0, all.Count).ToArray();
        var state = unchecked((ulong)seed);
        for (var i = 0; i < cap; i++)
        {
            var j = i + (int)(Next(ref state) % (ulong)(indices.Length - i));
            (indices[i], indices[j]) = (indices[j], indices[i]);
        }

        return [.. indices.Take(cap).Order().Select(index => all[index])];
    }

    public static IReadOnlyList<T> Stratified<T, TKey>(IReadOnlyList<T> all, Func<T, TKey> key, int cap, int seed)
        where TKey : notnull
    {
        if (all.Count <= cap)
        {
            return all;
        }

        var strata = all.Select((item, index) => (Item: item, Index: index))
            .GroupBy(pair => key(pair.Item))
            .Select(group => group.ToList())
            .ToList();
        var shares = Shares([.. strata.Select(stratum => stratum.Count)], cap);
        var picked = strata.SelectMany((stratum, i) => Pick(stratum, shares[i], seed));
        return [.. picked.OrderBy(pair => pair.Index).Select(pair => pair.Item)];
    }

    private static int[] Shares(IReadOnlyList<int> sizes, int cap)
    {
        var shares = new int[sizes.Count];
        var open = Enumerable.Range(0, sizes.Count).ToList();
        var left = cap;
        while (left > 0 && open.Count > 0)
        {
            var each = Math.Max(1, left / open.Count);
            foreach (var stratum in open.ToList())
            {
                var give = Math.Min(Math.Min(each, sizes[stratum] - shares[stratum]), left);
                shares[stratum] += give;
                left -= give;
                if (shares[stratum] == sizes[stratum])
                {
                    open.Remove(stratum);
                }
            }
        }

        return shares;
    }

    private static ulong Next(ref ulong state)
    {
        unchecked
        {
            state += 0x9E3779B97F4A7C15UL;
            var z = state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
