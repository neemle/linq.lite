using Xunit;

namespace LinqLite.Integration.Tests;

public sealed class ToArrayPoolTests
{
    private const string Marker = """
        using System;
        using System.Buffers;
        using System.Collections.Generic;
        using System.Linq;

        var items = new int[1000];
        for (var i = 0; i < items.Length; i++) items[i] = 0x5A5A0000 + i + 1;
        var results = new List<int>();
        var kept = new List<object>();
        for (var round = 0; round < 3; round++)
        {
            results.Add(Chain(items, int.MaxValue, kept));
            results.Add(Chain(items, 700, kept));
            results.Add(Chain(items, 5, kept));
            results.Add(Generic(items, int.MaxValue, kept));
            results.Add(Generic(items, 700, kept));
            results.Add(Page(items, int.MaxValue, kept));
            results.Add(Page(items, 700, kept));
            results.Add(Page(items, 30, kept));
            results.Add(Mapped(items, int.MaxValue, kept));
            results.Add(Mapped(items, 700, kept));
            results.Add(Mapped(items, 30, kept));
        }
        Console.WriteLine(string.Join(",", results));
        Console.WriteLine(Readable());
        GC.KeepAlive(kept);

        static int Chain(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = items.Where(x => ++seen == fail ? throw new InvalidOperationException("boom") : x > 0)
                    .ToArray();
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Page(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = items.Where(x => ++seen == fail ? throw new InvalidOperationException("boom") : x > 0)
                    .Skip(3).Take(900).ToArray();
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Mapped(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = items.Where(x => x > 0).Skip(3)
                    .Select(x => ++seen == fail ? throw new InvalidOperationException("boom") : x).ToArray();
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Generic(int[] items, int fail, List<object> kept)
        {
            try
            {
                var seen = 0;
                var answer = G.Buffered(
                    items,
                    x => ++seen == fail ? throw new InvalidOperationException("boom") : x > 0,
                    x => x + 1);
                kept.Add(answer);
                return answer.Length;
            }
            catch (InvalidOperationException)
            {
                return -1;
            }
        }

        static int Readable()
        {
            var found = 0;
            var held = new List<int[]>();
            for (var size = 16; size <= 512; size <<= 1)
            {
                for (var take = 0; take < 8; take++)
                {
                    var buffer = ArrayPool<int>.Shared.Rent(size);
                    held.Add(buffer);
                    found += buffer.Count(value => value > 0x5A5A0000 && value <= 0x5A5A0000 + 1002);
                }
            }
            return found;
        }

        static class G
        {
            public static U[] Buffered<T, U>(T[] a, Func<T, bool> p, Func<T, U> f) => a.Where(p).Select(f).ToArray();
        }
        """;

    private const string RetentionProgram = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using System.Runtime.CompilerServices;

        Fill();
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Console.WriteLine(Boxed.Weak.Count(w => w.IsAlive));

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Fill()
        {
            var items = new int[3000];
            for (var i = 0; i < items.Length; i++) items[i] = i;
            var kept = G.Kept(items, x => x % 2 == 0, x => new Boxed(x));
            var again = G.Chained(items, x => x % 2 == 1, x => x + 1, x => new Boxed(x));
            var closed = items.Where(x => x % 3 == 0).Select(x => new Boxed(x)).ToArray();
        }

        static class G
        {
            public static U[] Kept<T, U>(T[] a, Func<T, bool> p, Func<T, U> f) => a.Where(p).Select(f).ToArray();

            public static V[] Chained<T, U, V>(T[] a, Func<T, bool> p, Func<T, U> f, Func<U, V> g)
                => a.Where(p).Select(f).Select(g).ToArray();
        }

        sealed class Boxed
        {
            public static readonly List<WeakReference> Weak = new();

            public Boxed(int value)
            {
                Value = value;
                Weak.Add(new WeakReference(this));
            }

            public int Value { get; }
        }
        """;

    [Fact]
    public void NoValueIsReadableInThePoolAfterBufferedToArrayCallsThatAnswerOrThrow()
    {
        var generated = Harness.Run(Marker);
        var classic = Harness.Classic(Marker);

        Assert.NotEmpty(generated.GeneratedSources);
        var answers = generated.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(classic.Output.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)[0], answers[0]);
        Assert.Equal("0", answers[1]);
    }

    [Fact]
    public void ElementsDroppedAfterABufferedToArrayAreNotKeptAliveByThePool()
    {
        var classic = Harness.Classic(RetentionProgram);
        var generated = Harness.Run(RetentionProgram);

        Assert.NotEmpty(generated.GeneratedSources);
        Assert.Equal("0", classic.Output.Trim());
        Assert.Equal("0", generated.Output.Trim());
    }
}
