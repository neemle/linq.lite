// One call site inside a generic method: the carrier and the slot of a generic site.
internal static class Site0
{
    public static int Run(int[] items) => Counted(items, static x => x > 2);

    private static int Counted<T>(T[] items, Func<T, bool> keep) => items.Where(keep).Count();
}
