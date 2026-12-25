namespace LinqLite.Integration.Tests;

// The runner runs the cases of one class in turn, so a heavy theory is dealt to several classes.
internal static class ParallelLanes
{
    public const int Count = 4;

    public static IEnumerable<T> Of<T>(IEnumerable<T> cases, int lane) =>
        cases.Where((_, position) => position % Count == lane);
}
