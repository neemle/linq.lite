// Provenance: LINQ-358, FULL, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ReadOnlyInterfaceShadowTests
{
    [Theory]
    [InlineData("IReadOnlyList")]
    [InlineData("IReadOnlyCollection")]
    public void ReferencedPolyfillDoesNotBreakToList(string name)
    {
        var token = TestContext.Current.CancellationToken;
        token.ThrowIfCancellationRequested();

        var api = Harness.Library($$"""
            public static class Data
            {
                public static global::System.Collections.Generic.{{name}}<int>
                    Values() => new int[] { 1, 2, 3 };
            }
            """, "ModernApi");

        var polyfill = Harness.Library($$"""
            namespace System.Collections.Generic
            {
                public interface {{name}}<out T> : IEnumerable<T>
                {
                    int Count { get; }
                }
            }
            """, "LegacyCompatibility");

        const string source = """
            using System.Linq;

            var values = Data.Values();
            global::System.Console.WriteLine(
                values.Prepend(0).ToList().Count);
            """;

        Assert.Empty(Harness.Build(source, false, api, polyfill));

        token.ThrowIfCancellationRequested();

        Assert.Empty(Harness.Build(source, true, api, polyfill));
    }
}
