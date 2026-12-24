// The measured chain and the same chain as nested calls of System.Linq.
internal static class Sites
{
    public static int Ours(int[] items, Func<int, bool> keep, Func<int, int> selector) =>
        items.Where(keep).Select(selector).Sum();

    public static int Linq(int[] items, Func<int, bool> keep, Func<int, int> selector) =>
        Enumerable.Sum(Enumerable.Select(Enumerable.Where(items, keep), selector));

    public static int Busy(int x)
    {
        var value = x;
        for (var i = 0; i < 100; i++)
        {
            value = (value * 31 + i) % 1009;
        }

        return value < 0 ? 0 : x + 1;
    }
}
