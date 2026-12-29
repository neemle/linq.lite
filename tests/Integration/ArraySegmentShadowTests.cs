// Provenance: LINQ-358, FULL, round 2.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ArraySegmentShadowTests
{
    [Fact]
    public void ReferencedArraySegmentPolyfillDoesNotBreakToList()
    {
        var token = TestContext.Current.CancellationToken;
        token.ThrowIfCancellationRequested();

        var api = Harness.Library("""
            public static class Data
            {
                public static global::System.ArraySegment<int> Values() =>
                    new global::System.ArraySegment<int>(
                        new int[] { 1, 2, 3 });
            }
            """, "ModernApi");

        var polyfill = Harness.Library("""
            namespace System
            {
                public readonly struct ArraySegment<T>
                {
                    public ArraySegment(T[] array)
                    {
                        Array = array;
                    }

                    public T[] Array { get; }
                    public int Offset => 0;
                    public int Count => Array.Length;
                }
            }
            """, "LegacyCompatibility");

        const string source = """
            using System.Linq;

            var values = Data.Values();
            global::System.Console.WriteLine(
                values.Where(x => x > 0).ToList().Count);
            """;

        Assert.Empty(Harness.Build(source, false, api, polyfill));

        token.ThrowIfCancellationRequested();

        Assert.Empty(Harness.Build(source, true, api, polyfill));
    }
}
