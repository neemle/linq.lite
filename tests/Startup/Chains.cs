// One call site: startup-sources copies this class once for each site of a program.
internal static class Site0
{
    public static int Run(int[] items) => items.Where(x => x > 2).Select(x => x * 2).Count();
}
