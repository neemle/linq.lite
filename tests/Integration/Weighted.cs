namespace LinqLite.Integration.Tests;

internal static class Weighted
{
    // One entry, drawn as often as its weight says.
    public static T Pick<T>(IReadOnlyList<(int Weight, T Value)> entries, Random random)
    {
        var total = 0;
        foreach (var entry in entries)
        {
            total += entry.Weight;
        }

        var at = random.Next(total);
        foreach (var entry in entries)
        {
            at -= entry.Weight;
            if (at < 0)
            {
                return entry.Value;
            }
        }

        throw new InvalidOperationException("The weights do not add up.");
    }
}
