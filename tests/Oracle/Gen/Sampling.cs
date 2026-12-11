namespace LinqLite.Oracle;

public static class Sampling
{
    public const int Seed = 216;

    public const int Cap = 500;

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
