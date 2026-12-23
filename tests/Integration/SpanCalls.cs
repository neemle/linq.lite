namespace LinqLite.Integration.Tests;

// C# 14 lets an array bind to the span methods of MemoryExtensions, and they win over System.Linq. Which of Min and
// Max it offers differs between frameworks (.NET 11 has them), so a bare call on an array is a LINQ call on some only.
internal static class SpanCalls
{
    public static bool TakesOverOnAnArray(string method) =>
        method is "Min" or "Max" && typeof(MemoryExtensions).GetMethods().Any(found => found.Name == method);
}
