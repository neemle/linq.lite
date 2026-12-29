// A reducing terminal over a Concat that holds a List<T> subclass throws no deeper and no costlier than System.Linq.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class HandedReducingThrowTests
{
    private const string Members = """
        sealed class Own : List<int>
        {
        }

        static void Fused(List<int> a, List<int> b, Func<int, TERMINAL_ARGUMENT> q)
            => _ = a.Concat(b).TERMINAL(q);

        static void Linq(List<int> a, List<int> b, Func<int, TERMINAL_ARGUMENT> q)
            => _ = Enumerable.TERMINAL(Enumerable.Concat(a, b), q);

        public static Probe Make()
        {
            List<int> a = FIRST;
            List<int> b = SECOND;

            Func<int, TERMINAL_ARGUMENT> q = x =>
                Calls.Hit(10) == 2
                    ? throw new InvalidOperationException("boom")
                    : RESULT;

            return new Probe(() => Fused(a, b, q), () => Linq(a, b, q));
        }
        """;

    private const string Subclass = "new Own { 1, 2 }";

    private const string Plain = "new List<int> { 3, 4 }";

    [Theory]
    [InlineData("Sum", "int", "x", Subclass, Plain)]
    [InlineData("LongCount", "bool", "true", Plain, Subclass)]
    [InlineData("MaxBy", "int", "x", Subclass, Plain)]
    public void AThrowingSelectorAddsNoFrame(
        string terminal,
        string argument,
        string result,
        string first,
        string second)
    {
        var members = Members
            .Replace("TERMINAL_ARGUMENT", argument, StringComparison.Ordinal)
            .Replace("TERMINAL", terminal, StringComparison.Ordinal)
            .Replace("RESULT", result, StringComparison.Ordinal)
            .Replace("FIRST", first, StringComparison.Ordinal)
            .Replace("SECOND", second, StringComparison.Ordinal);

        ThrowComparison.Holds(
            [new ThrowRow("subclass.Concat." + terminal, 2, members)],
            "-p:Configuration=Debug");
    }
}
