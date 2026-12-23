namespace LinqLite.Integration.Tests;

internal static class SpanCalls
{
    public static bool TakesOverOnAnArray(string method) =>
        method is "Min" or "Max" && typeof(MemoryExtensions).GetMethods().Any(found => found.Name == method);
}
