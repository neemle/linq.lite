// One reference static and no chain: what one block of statics costs at start-up, whatever its size.
internal static class Site0
{
    private static object? s_slot;

    public static int Run(int[] items) => Interlocked.Exchange(ref s_slot, items) is null ? 0 : 1;
}
