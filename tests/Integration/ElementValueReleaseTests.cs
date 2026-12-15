using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ElementValueReleaseTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        var kept = new List<(string Name, WeakReference Weak)>
        {
            ("closed contains", Closed.Contains()),
            ("closed element at", Closed.ElementAt()),
            ("closed element at or default", Closed.ElementAtOrDefault()),
            ("where contains", Where.Contains()),
            ("where element at", Where.ElementAt()),
            ("select contains", Select.Contains()),
            ("select element at", Select.ElementAt()),
            ("push contains", Push.Contains()),
            ("push element at", Push.ElementAt()),
            ("push element at or default", Push.ElementAtOrDefault()),
            ("push tail element at", Push.TailElementAt()),
            ("push tail contains", Push.TailContains()),
        };

        for (var round = 0; round < 3; round++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        foreach (var (name, weak) in kept)
        {
            Console.WriteLine(name + " " + (weak.IsAlive ? "retained" : "released"));
        }

        static class Closed
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference Contains()
            {
                var value = new object();
                var found = new[] { new object(), value }.Where(x => true).Contains(value);
                return found ? new WeakReference(value) : throw new InvalidOperationException();
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference ElementAt()
            {
                var value = new object();
                var found = new[] { new object(), value }.Where(x => true).ElementAt(1);
                return new WeakReference(found);
            }

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference ElementAtOrDefault()
            {
                var value = new object();
                var found = new List<object> { new object(), value }.Select(x => x).ElementAtOrDefault(1);
                return new WeakReference(found);
            }
        }

        static class Where
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference Contains() => Has(new object());

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference ElementAt() => At(new object[] { new(), new() });

            static WeakReference Has<T>(T value) =>
                new[] { value, value }.Where(x => true).Contains(value)
                    ? new WeakReference(value) : throw new InvalidOperationException();

            static WeakReference At<T>(T[] values) => new(values.Where(x => true).ElementAt(1));
        }

        static class Select
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference Contains() => Has(new object());

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference ElementAt() => At(new object[] { new(), new() });

            static WeakReference Has<T>(T value) =>
                new[] { value }.Select(x => x).Contains(value)
                    ? new WeakReference(value)
                    : throw new InvalidOperationException();

            static WeakReference At<T>(T[] values) => new(values.Select(x => x).ElementAt(1));
        }

        static class Push
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference Contains() => Has(new object());

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference ElementAt() => At(new object[] { new(), new() });

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference ElementAtOrDefault() => OrDefault(new object[] { new(), new() });

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference TailElementAt() => Tail(new object[] { new(), new(), new() });

            [MethodImpl(MethodImplOptions.NoInlining)]
            public static WeakReference TailContains() => TailHas(new object());

            static WeakReference Has<T>(T value) =>
                new[] { value }.Select(x => x).Select(x => x).Contains(value)
                    ? new WeakReference(value) : throw new InvalidOperationException();

            static WeakReference At<T>(T[] values) => new(values.Select(x => x).Select(x => x).ElementAt(1));

            static WeakReference OrDefault<T>(T[] values) =>
                new(values.Select(x => x).Select(x => x).ElementAtOrDefault(1));

            static WeakReference Tail<T>(T[] values) => new(values.Select(x => x).Where(x => true).ElementAt(2));

            static WeakReference TailHas<T>(T value) =>
                new[] { value }.Select(x => x).Where(x => true).Contains(value)
                    ? new WeakReference(value) : throw new InvalidOperationException();
        }
        """;

    [Fact]
    public void NoCarrierOrTailKeepsTheValueOrTheElementAfterTheCallAnswers()
    {
        var result = Parity.Intercepted(Program);

        Assert.Null(result.Failure);
        var lines = result.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(12, lines.Length);
        Assert.All(lines, line => Assert.EndsWith(" released", line, StringComparison.Ordinal));
    }
}
