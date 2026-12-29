// Provenance: LINQ-353, FULL, round 1.
using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class EmptyConcatPartitionThrowTests
{
    [Fact]
    public void EmptyConcatBeforeSkipDoesNotAddATerminalFrame()
    {
        TestContext.Current.CancellationToken.ThrowIfCancellationRequested();

        const string members = """
            static void Fused(
                int[] a, int[] b, Func<int, bool> p, Func<int, bool> q)
                => _ = a.Concat(b).Skip(1).Where(p).Count(q);

            static void Linq(
                int[] a, int[] b, Func<int, bool> p, Func<int, bool> q)
                => _ = Enumerable.Count(
                    Enumerable.Where(
                        Enumerable.Skip(Enumerable.Concat(a, b), 1), p), q);

            public static Probe Make()
            {
                int[] a = Array.Empty<int>();
                int[] b = { 1, 2, 3, 4 };

                Func<int, bool> p = x =>
                {
                    Calls.Hit(0);
                    return true;
                };

                Func<int, bool> q = x =>
                    Calls.Hit(10) == 2
                        ? throw new InvalidOperationException("boom")
                        : true;

                return new Probe(
                    () => Fused(a, b, p, q),
                    () => Linq(a, b, p, q));
            }
            """;

        ThrowComparison.Holds(
            [new ThrowRow("empty.Concat.Skip.Where.Count", 4, members)],
            "-p:Configuration=Debug");
    }
}
