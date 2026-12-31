// Single and Sum over a Concat that holds a List<T> subclass throw no deeper and no costlier than System.Linq.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ForeignTwinThrowTests
{
    private const string Members = """
        sealed class Own : List<int>
        {
        }

        static void Fused(List<int> a, List<int> b) => _ = a.Concat(b).CALL;

        static void Linq(List<int> a, List<int> b) => _ = Enumerable.Concat(a, b).CALL;

        public static Probe Make()
        {
            List<int> a = FIRST;
            List<int> b = SECOND;

            return new Probe(() => Fused(a, b), () => Linq(a, b));
        }
        """;

    private const string None = "new List<int>()";

    private const string Two = "new Own { 1, 2 }";

    private const string Large = "new Own { int.MaxValue }";

    [Theory]
    [InlineData("Single()", Two, None)]
    [InlineData("Sum()", Large, Large)]
    public void AThrowingTerminalAddsNoFrame(string call, string first, string second)
    {
        var members = Members
            .Replace("CALL", call, StringComparison.Ordinal)
            .Replace("FIRST", first, StringComparison.Ordinal)
            .Replace("SECOND", second, StringComparison.Ordinal);

        ThrowComparison.Holds([new ThrowRow("subclass.Concat." + call, 2, members)], "-p:Configuration=Debug");
    }
}
